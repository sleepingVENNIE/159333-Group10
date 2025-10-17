using AlumniPlatform.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace AlumniPlatform.Controllers
{
    public class HomeController : Controller
    {
        private ApplicationUserManager _userManager;
        AlumniNetworkingPlatformContext context = new AlumniNetworkingPlatformContext();
        public HomeController()
        {
        }

        public HomeController(ApplicationUserManager userManager, ApplicationSignInManager signInManager)
        {
            UserManager = userManager;
         
        }
        public ApplicationUserManager UserManager
        {
            get
            {
                return _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            }
            private set
            {
                _userManager = value;
            }
        }
       
        [Authorize]
        public ActionResult Index()
        {
            //return RedirectToAction("Details", "Account");
            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        [Authorize] // 仅登录用户可访问
        public ActionResult Contact(string userId = null, int? groupId = null) // 新增groupId参数，支持直接进入群聊
        {
            var currentUserId = User.Identity.GetUserId();
            if (string.IsNullOrEmpty(currentUserId))
            {
                return RedirectToAction("Login", "Account"); // 双重保险：未获取到用户ID时跳转登录
            }

            #region 1. 加载联系人列表（去重+排除当前用户）
            // 1.1 获取当前用户相关的所有消息
            var userMessages = context.Messages
                .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId)
                .ToList();

            // 1.2 提取所有相关用户ID（发送方+接收方），排除当前用户自身，去重
            var relatedUserIds = userMessages
                .Select(m => m.SenderId)
                .Concat(userMessages.Select(m => m.ReceiverId)).Concat(new List<string> { userId})
                .Where(id => id != currentUserId) // 排除自己
                .Distinct()
                .ToList();

            // 1.3 加载联系人用户信息（避免重复查询）
            var contacts = context.Users
                .Where(u => relatedUserIds.Contains(u.Id)&&u.Name!= "MessageAssistant")
                .ToList();
            ViewBag.HisContact = contacts;
            #endregion

            #region 2. 加载群聊列表（当前用户参与的群聊）
            var userGroups = context.ChatGroups
                .Where(g => g.Members.Any(m => m.UserId == currentUserId)) // 仅包含当前用户是成员的群聊
                .ToList();
            ViewBag.HisGroup = userGroups;
            #endregion
            var msgManager = context.Users.FirstOrDefault(a => a.Name == "MessageAssistant");
            if (msgManager != null)
            {
                ViewBag.MsgManagerId = msgManager.Id;
                ViewBag.MsgManagerName = msgManager.Name;
            }
            #region 3. 初始化聊天对象（优先群聊→再私聊→默认第一个联系人）

            // 3.1 优先处理群聊（如果传入groupId）
            if (groupId.HasValue)
            {
                var targetGroup = userGroups.FirstOrDefault(g => g.Id == groupId.Value);
                if (targetGroup != null)
                {
                    ViewBag.ActiveGroupId = targetGroup.Id;
                    ViewBag.ActiveGroupName = targetGroup.Name;
                    return View(); // 直接返回群聊页面
                }
            }

            // 3.2 处理私聊（如果传入userId，或默认第一个联系人）
            ApplicationUser targetUser = null;
            if (!string.IsNullOrEmpty(userId))
            {
                // 传入了userId：验证该用户是否在联系人列表中（避免恶意访问）
                targetUser = contacts.FirstOrDefault(u => u.Id == userId);
            }
            else
            {
                // 未传入userId：默认选择第一个联系人
                targetUser = contacts.FirstOrDefault();
            }

            // 3.3 绑定私聊视图数据
            if (targetUser != null)
            {
                ViewBag.ContactId = targetUser.Id;
                ViewBag.ContactName = targetUser.Name;
            }
           

            #endregion

            return View();
        }
        // 创建群聊页面
        [Authorize]
        public ActionResult CreateGroup()
        {
            // 获取当前用户ID
            var currentUserId = User.Identity.GetUserId();

            // 获取所有校友（排除当前用户）
            using (var context = new AlumniNetworkingPlatformContext())
            {
                var alumniList = context.Alumni
                    .Where(a => a.Id != currentUserId)
                    .ToList();

                // 获取所有学生（排除当前用户）
                var studentList = context.Students
                    .Where(s => s.Id != currentUserId)
                    .ToList();

                ViewBag.AlumniList = alumniList;
                ViewBag.StudentList = studentList;
            }


            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateGroup(string Name, List<string> selectedMembers)
        {
            try
            {
                // 1. 获取当前登录用户ID
                var currentUserId = User.Identity.GetUserId();
                if (currentUserId == null)
                    return Json(new { success = false, message = "请先登录" });
                if (context.ChatGroups.Any(a => a.Name == Name))
                {
                    return Json(new { success = false, message = "群聊名称已存在，请更换" });
                }
                // 2. 调用服务层创建群聊
                var chatGroup = CreateGroupAsync(Name, currentUserId, selectedMembers);


                // 3. 创建成功：跳转群聊列表或群聊详情页
                return Json(new { success = true, id = chatGroup.Id, memIds= selectedMembers, redirectUrl = Url.Action("Details", "ChatGroup", new { id = chatGroup.Id }) });
            }
            catch (ArgumentException ex)
            {
                // 参数错误（如群名为空、未选成员）
                return Json(new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                // 业务逻辑错误（如无效用户ID）
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                // 其他未知错误
                return Json(new { success = false, message = "创建群聊失败：" + ex.Message });
            }
        }
        /// <summary>
        /// 创建群聊（核心逻辑）
        /// </summary>
        private ChatGroup CreateGroupAsync(string groupName, string creatorId, List<string> selectedMemberIds)
        {
            // 1. 验证参数
            if (string.IsNullOrWhiteSpace(groupName))
                throw new ArgumentException("群聊名称不能为空", nameof(groupName));
            if (string.IsNullOrWhiteSpace(creatorId))
                throw new ArgumentException("创建者ID不能为空", nameof(creatorId));
            if (selectedMemberIds == null || !selectedMemberIds.Any())
                throw new ArgumentException("请至少选择一名群成员", nameof(selectedMemberIds));

            // 2. 去重并添加创建者（确保创建者也是群成员）
            var uniqueMemberIds = selectedMemberIds.Distinct().ToList();
            if (!uniqueMemberIds.Contains(creatorId))
                uniqueMemberIds.Add(creatorId);

            // 3. 验证成员ID是否存在（避免无效ID）
            var existingUserIds = context.Users
                .Where(u => uniqueMemberIds.Contains(u.Id))
                .Select(u => u.Id)
                .ToList();
            var invalidIds = uniqueMemberIds.Except(existingUserIds).ToList();
            if (invalidIds.Any())
                throw new InvalidOperationException($"以下用户ID不存在：{string.Join(",", invalidIds)}");
            selectedMemberIds = uniqueMemberIds;
            // 4. 创建群聊对象
            var chatGroup = new ChatGroup
            {
                Name = groupName.Trim(),
                CreatedAt = DateTime.UtcNow,
                OwnerId = creatorId
            };

            // 5. 创建群成员关联（批量添加）
            //var groupMembers = uniqueMemberIds.Select(userId => new GroupMember
            //{
            //    Group = chatGroup,
            //    UserId = userId
            //}).ToList();
            var GroupMember = new GroupMember
            {
                Group = chatGroup,
                UserId = creatorId
            };
            // 6. 保存到数据库
            context.ChatGroups.Add(chatGroup);
            context.GroupMembers.Add(GroupMember);
            context.SaveChanges();

            return chatGroup;
        }

        // 加入群聊页面
        [Authorize]
        public ActionResult JoinGroup()
        {
            var currentUserId = User.Identity.GetUserId();
            var availableGroups = context.ChatGroups
                   // 核心条件：群聊的成员中不包含当前用户
                   .Where(g => !g.Members.Any(m => m.UserId == currentUserId))
                   // 按创建时间倒序（最新的群聊排在前面）
                   .OrderByDescending(g => g.CreatedAt)
                   // 预加载成员集合（避免后续访问时的延迟加载）
                   .Include(g => g.Members)
                   .ToList();
            ViewBag.Groups = availableGroups;
            return View();
        }

        /// <summary>
        /// 加入群聊接口
        /// </summary>
        //[HttpPost]

        //[Authorize] // 仅登录用户可调用   -目前暂未使用此方法
        //public ActionResult JoinGroup(int groupId)
        //{
        //    try
        //    {
        //        // 1. 获取当前登录用户ID
        //        var currentUserId = User.Identity.GetUserId();
        //        if (string.IsNullOrEmpty(currentUserId))
        //        {
        //            return Json(new { success = false, message = "请先登录" });
        //        }

        //        // 2. 验证群聊是否存在
        //        var group = context.ChatGroups
        //            .Include(g => g.Members) // 加载群成员，避免重复查询
        //            .FirstOrDefault(g => g.Id == groupId);
        //        if (group == null)
        //        {
        //            return Json(new { success = false, message = "该群聊不存在或已被解散" });
        //        }

        //        // 3. 验证是否已加入该群聊
        //        var isAlreadyMember = group.Members.Any(m => m.UserId == currentUserId);
        //        if (isAlreadyMember)
        //        {
        //            return Json(new { success = false, message = "您已加入该群聊，无需重复加入" });
        //        }

        //        // 4. 加入群聊：添加群成员记录
        //        group.Members.Add(new GroupMember
        //        {
        //            UserId = currentUserId,

        //        });

        //        // 5. 保存数据库
        //        context.SaveChanges();

        //        // 6. 返回成功结果
        //        return Json(new { success = true, message = "加入群聊成功" });
        //    }
        //    catch (Exception ex)
        //    {
        //        // 异常处理
        //        Console.Error.WriteLine("加入群聊异常：" + ex.Message);
        //        return Json(new { success = false, message = "服务器内部错误" });
        //    }
        //}

       

        [HttpPost]
        public ActionResult GroupReName(int groupId, string name)
        {
            if (context.ChatGroups.Any(a => a.Name == name && a.Id != groupId))
            {
                return Json(new { success = false, message = "群聊名称已存在，请更换" });
            }
            var group = context.ChatGroups.FirstOrDefault(a => a.Id == groupId);
            if (group == null)
            {
                return Json(new { success = false, message = "群聊信息有误" });
            }
            group.Name = name;
            context.SaveChanges();
            return Json(new { success = true, message = "修改成功" });
        }
        [HttpGet]
        public ActionResult GroupMembers(int groupId)
        {
            try
            {
                // 1. 获取当前登录用户ID（用于权限校验）
                var currentUserId = User.Identity.GetUserId();
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Json(new { success = false, message = "请先登录" }, JsonRequestBehavior.AllowGet);
                }

                // 2. 查询群聊（预加载成员和关联的用户信息，避免延迟加载导致的空引用）
                var group = context.ChatGroups
                    .Include(g => g.Members)       // 预加载群成员
                    .Include(g => g.Members.Select(m => m.User)) // 预加载成员关联的用户信息
                    .FirstOrDefault(g => g.Id == groupId);

                // 3. 校验群聊是否存在
                if (group == null)
                {
                    return Json(new { success = false, message = "群聊不存在或已解散" }, JsonRequestBehavior.AllowGet);
                }

                // 4. 权限校验：仅群成员可查看群成员列表（关键：防止越权访问）
                var isGroupMember = group.Members.Any(m => m.UserId == currentUserId);
                if (!isGroupMember)
                {
                    return Json(new { success = false, message = "您无权查看该群聊的成员信息" }, JsonRequestBehavior.AllowGet);
                }

                // 5. 构造返回数据（只返回前端需要的字段，避免暴露敏感信息）
                var memberList = group.Members
                    .Select(m => new
                    {
                        Id = m.UserId,          // 用户ID（前端用于判断是否为自己/移除成员）
                        UserName = m.User?.Name ?? "未知用户", // 用户名（处理用户信息可能为空的情况）

                    })
                    .ToList();

                // 6. 返回成功结果（success必须为true，前端才能正确处理）
                return Json(
                    new { success = true,ownerId=group.OwnerId, data = memberList, message = "加载成功" },
                    JsonRequestBehavior.AllowGet // 必须添加：GET请求返回JSON需允许
                );
            }
            catch (Exception ex)
            {
                // 异常处理：记录日志并返回错误信息
                Console.Error.WriteLine("加载群成员失败：" + ex.Message);
                return Json(new { success = false, message = "服务器内部错误" }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        [Authorize] // 仅登录用户可访问
        public ActionResult RemoveMember(int groupId, string userId)
        {
            try
            {
                // 1. 基础参数校验
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "请指定要移除的成员ID" });
                }

                // 2. 获取当前操作人ID（群主/管理员）
                var operatorId = User.Identity.GetUserId();
                if (string.IsNullOrEmpty(operatorId))
                {
                    return Json(new { success = false, message = "请先登录" });
                }

                // 3. 查询群聊及成员信息（预加载关联数据）
                var group = context.ChatGroups
                    .Include(g => g.Members)
                    .FirstOrDefault(g => g.Id == groupId);

                // 4. 验证群聊是否存在
                if (group == null)
                {
                    return Json(new { success = false, message = "群聊不存在或已解散" });
                }

                // 5. 验证操作人是否为群成员
                var isOperatorInGroup = group.Members.Any(m => m.UserId == operatorId);
                if (!isOperatorInGroup)
                {
                    return Json(new { success = false, message = "您不是该群聊成员，无法执行操作" });
                }

                // 6. 验证操作人是否为群主（只有群主可移除成员）


                // 7. 验证目标成员是否在群聊中
                var memberToRemove = group.Members.FirstOrDefault(m => m.UserId == userId);
                if (memberToRemove == null)
                {
                    return Json(new { success = false, message = "该用户不是本群成员" });
                }

                // 8. 禁止移除群主自己


                // 9. 执行移除操作
                context.GroupMembers.Remove(memberToRemove);
                context.SaveChanges();

                // 10. 返回成功结果
                return Json(new { success = true, message = "成员已成功移除" });
            }
            catch (Exception ex)
            {
                // 记录异常日志（生产环境建议使用日志框架）
                Console.WriteLine($"移除群成员错误：{ex.Message}");
                return Json(new { success = false, message = "操作失败，请稍后重试" });
            }
        }

        [HttpPost]
        [Authorize] // 仅登录用户可访问

        public ActionResult AddMember(int groupId, string Email)
        {
            try
            {
                // 1. 基础参数校验
                if (groupId <= 0)
                {
                    return Json(new { success = false, message = "无效的群聊ID" });
                }
                if (string.IsNullOrEmpty(Email))
                {
                    return Json(new { success = false, message = "请指定要添加的用户Email" });
                }

                // 2. 获取当前操作人ID（必须是群主）
                var operatorId = User.Identity.GetUserId();
                if (string.IsNullOrEmpty(operatorId))
                {
                    return Json(new { success = false, message = "请先登录" });
                }

                // 3. 查询群聊信息（预加载成员，避免延迟加载问题）
                var group = context.ChatGroups
                    .Include(g => g.Members) // 加载群成员
                    .FirstOrDefault(g => g.Id == groupId);
                if (group == null)
                {
                    return Json(new { success = false, message = "群聊不存在或已解散" });
                }

                // 4. 权限校验：只有群主可以添加成员


                // 5. 验证目标用户是否存在
                var targetUser = context.Users.FirstOrDefault(u => u.Email == Email);
                if (targetUser == null)
                {
                    return Json(new { success = false, message = "该用户不存在" });
                }

                // 6. 验证目标用户是否已在群中（避免重复添加）
                bool isAlreadyMember = group.Members.Any(m => m.UserId == targetUser.Id);
                if (isAlreadyMember)
                {
                    return Json(new { success = false, message = "该用户已在群聊中" });
                }

                // 7. 执行添加操作：创建群成员记录
                //group.Members.Add(new GroupMember
                //{
                //    GroupId = groupId,
                //    UserId = targetUser.Id,

                //});

                // 8. 保存到数据库
               // context.SaveChanges();

                // 9. 返回成功结果
                return Json(new { success = true, message = "成员添加成功" });
            }
            catch (Exception ex)
            {
                // 记录异常日志（生产环境建议使用日志框架）
                Console.WriteLine($"添加群成员异常：{ex.Message}");
                return Json(new { success = false, message = "服务器错误，添加失败" });
            }
        }
    }
}