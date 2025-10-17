using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using System;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using AlumniPlatform.Models;
using System.Security.Claims;
using AlumniPlatform.Chat;
using System.Data.Entity;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using System.Web.Mvc;
namespace AlumniPlatform
{
    [HubName("chatHub")]
    public class ChatHub : Hub
    {
        private readonly MessageService _messageService;
        private string _currentUserId;
        private AlumniNetworkingPlatformContext _dbContext = new AlumniNetworkingPlatformContext();
        public ChatHub()
        {
            _messageService = new MessageService(); // 实际项目建议使用依赖注入
        }

        // 获取当前用户ID（修复：确保从Claims正确提取）
        private string CurrentUserId
        {
            get
            {
                if (!string.IsNullOrEmpty(_currentUserId))
                    return _currentUserId;

                var claimsIdentity = Context.User.Identity as ClaimsIdentity;
                if (claimsIdentity != null)
                {
                    _currentUserId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                }
                return _currentUserId ?? "";
            }
        }

        #region 连接与断开（修复：群聊组命名统一）
        public override Task OnConnected()
        {
            if (!string.IsNullOrEmpty(CurrentUserId))
            {
                Groups.Add(Context.ConnectionId, $"User_{CurrentUserId}");
                var userGroups = GetUserGroupKeys(CurrentUserId); // 获取完整组名
                foreach (var groupKey in userGroups)
                {
                    Groups.Add(Context.ConnectionId, groupKey);
                }
            }
            return base.OnConnected();
        }

        public override Task OnDisconnected(bool stopCalled)
        {
            if (!string.IsNullOrEmpty(CurrentUserId))
            {
                Groups.Remove(Context.ConnectionId, $"User_{CurrentUserId}");
            }
            return base.OnDisconnected(stopCalled);
        }
        #endregion

        #region 发送消息（核心修复：推送目标与前端接收匹配）
        /// <summary>
        /// 发送私聊消息（修复：消息格式与前端接收字段对齐）
        /// </summary>
        public async Task SendPrivateMessage(string receiverId, string content)
        {
            if (string.IsNullOrEmpty(CurrentUserId))
            {
                Clients.Caller.showError("not login");
                return;
            }

            try
            {
                // 保存消息到数据库（假设MessageService已实现）
                var message = await _messageService.SendPrivateMessage(CurrentUserId, receiverId, content);
                var senderName = GetUserName(CurrentUserId);

                // 构造与前端接收字段完全匹配的消息对象
                var messageDto = new
                {
                    SenderId = CurrentUserId,       // 前端用msg.SenderId判断聊天对象
                    SenderName = senderName,        // 前端显示的发送者名称
                    Content = message.Content,      // 消息内容
                    SendTime = message.SentAt,      // 前端用于时间显示
                    IsOwnMessage = false            // 接收方看到的是"他人消息"
                };

                // 推送给接收者（使用固定格式的用户组）
                Clients.Group($"User_{receiverId}").receivePrivateMessage(messageDto);

                // 推送给发送者自己（标记为"自己的消息"）
                Clients.Caller.receivePrivateMessage(new
                {
                    messageDto.SenderId,
                    messageDto.SenderName,
                    messageDto.Content,
                    messageDto.SendTime,
                    IsOwnMessage = true
                });
            }
            catch (Exception ex)
            {
                Clients.Caller.showError($"send failed：{ex.Message}");
            }
        }

        public async Task ApplyToJoinGroup(int groupId)
        {


            try
            {
                var group = _dbContext.ChatGroups.FirstOrDefault(a => a.Id == groupId);
                if (group == null)
                {
                    Clients.Caller.showError("group not exist");
                    return;
                }
                var sysSend = _dbContext.Users.FirstOrDefault(a => a.Name == "MessageAssistant");
                var senderName = sysSend.Name;

                var userName = GetUserName(CurrentUserId);
                //由群聊助手发送给群主一条消息
                // 构造与前端接收字段完全匹配的消息对象
                var content = $"{userName} apply to join the group chat（{group.Name}）";
                var msg = await _messageService.SendPrivateMessage(sysSend.Id, group.OwnerId, content, true, CurrentUserId, groupId, false);

                var messageDto = new
                {
                    Id = msg.Id,
                    SenderId = sysSend.Id,       // 前端用msg.SenderId判断聊天对象
                    SenderName = senderName,        // 前端显示的发送者名称
                    UserId = CurrentUserId,
                    UserName = userName,
                    Content = content,      // 消息内容
                    SendTime = DateTime.Now,      // 前端用于时间显示
                    IsOwnMessage = false,           // 接收方看到的是"他人消息"
                    IsGroupApply = true,
                    GroupId = groupId,
                    GroupName = group.Name,
                };

                // 推送给接收者（使用固定格式的用户组）
                Clients.Group($"User_{group.OwnerId}").receivePrivateMessage(messageDto);

                // 推送给发送者自己（标记为"自己的消息"）
                Clients.Caller.receivePrivateMessage(new
                {
                    messageDto.SenderId,
                    messageDto.SenderName,
                    messageDto.Content,
                    messageDto.SendTime,
                    IsOwnMessage = true,
                    IsGroupApply = true,
                    GroupId = groupId,
                });
            }
            catch (Exception ex)
            {
                Clients.Caller.showError($"send failed failed：{ex.Message}");
            }
        }

        public async Task InviteToJoinGroup(int groupId,string userId)
        {


            try
            {
                var group = _dbContext.ChatGroups.FirstOrDefault(a => a.Id == groupId);
                if (group == null)
                {
                    Clients.Caller.showError("group not exist");
                    return;
                }
                var sysSend = _dbContext.Users.FirstOrDefault(a => a.Name == "MessageAssistant");
                var senderName = sysSend.Name;

                var userName = GetUserName(userId);
                //由群聊助手发送给群主一条消息
                // 构造与前端接收字段完全匹配的消息对象
                var content = $"{group.Owner.Name} invite you to join the group chat（{group.Name}）";
                var msg = await _messageService.SendPrivateMessage(sysSend.Id, userId, content, true, userId, groupId, false,true);

                var messageDto = new
                {
                    Id = msg.Id,
                    SenderId = sysSend.Id,       // 前端用msg.SenderId判断聊天对象
                    SenderName = senderName,        // 前端显示的发送者名称
                    UserId = userId,
                    UserName = userName,
                    Content = content,      // 消息内容
                    SendTime = DateTime.Now,      // 前端用于时间显示
                    IsOwnMessage = false,           // 接收方看到的是"他人消息"
                    IsGroupApply = true,
                    IsGroupInvite=true,
                    GroupId = groupId,
                    GroupName = group.Name,
                };

                // 推送给接收者（使用固定格式的用户组）
                Clients.Group($"User_{userId}").receivePrivateMessage(messageDto);

                // 推送给发送者自己（标记为"自己的消息"）
                //Clients.Caller.receivePrivateMessage(new
                //{
                //    messageDto.SenderId,
                //    messageDto.SenderName,
                //    messageDto.Content,
                //    messageDto.SendTime,
                //    IsOwnMessage = true,
                //    IsGroupApply = true,
                //    GroupId = groupId,
                //});
            }
            catch (Exception ex)
            {
                Clients.Caller.showError($"send failed：{ex.Message}");
            }
        }
        public async Task InviteToJoinGroupByEmail(int groupId, string InvireEmail)
        {

            try
            {
                var group = _dbContext.ChatGroups.FirstOrDefault(a => a.Id == groupId);
                if (group == null)
                {
                    Clients.Caller.showError("group not exist");
                    return;
                }
                var sysSend = _dbContext.Users.FirstOrDefault(a => a.Name == "MessageAssistant");
                var senderName = sysSend.Name;

                var inviteUser = _dbContext.Users.FirstOrDefault(a=>a.Email== InvireEmail);
                if (inviteUser==null)
                {
                    Clients.Caller.showError("The corresponding email address for the personnel does not exist.");
                    return;
                }
                var userName = inviteUser?.Name ?? inviteUser?.Email ?? "Unknown User"; 
                var currentUser= _dbContext.Users.FirstOrDefault(a => a.Id == CurrentUserId);
                //由群聊助手发送给群主一条消息
                // 构造与前端接收字段完全匹配的消息对象
                var content = $"{currentUser.Name} invite you to join the group chat（{group.Name}）";
                var msg = await _messageService.SendPrivateMessage(sysSend.Id, inviteUser.Id, content, true, inviteUser.Id, groupId, false, true);

                var messageDto = new
                {
                    Id = msg.Id,
                    SenderId = sysSend.Id,       // 前端用msg.SenderId判断聊天对象
                    SenderName = senderName,        // 前端显示的发送者名称
                    UserId = inviteUser.Id,
                    UserName = userName,
                    Content = content,      // 消息内容
                    SendTime = DateTime.Now,      // 前端用于时间显示
                    IsOwnMessage = false,           // 接收方看到的是"他人消息"
                    IsGroupApply = true,
                    IsGroupInvite = true,
                    GroupId = groupId,
                    GroupName = group.Name,
                };

                // 推送给接收者（使用固定格式的用户组）
                Clients.Group($"User_{inviteUser.Id}").receivePrivateMessage(messageDto);

                // 推送给发送者自己（标记为"自己的消息"）
                //Clients.Caller.receivePrivateMessage(new
                //{
                //    messageDto.SenderId,
                //    messageDto.SenderName,
                //    messageDto.Content,
                //    messageDto.SendTime,
                //    IsOwnMessage = true,
                //    IsGroupApply = true,
                //    GroupId = groupId,
                //});
            }
            catch (Exception ex)
            {
                Clients.Caller.showError($"send failed ：{ex.Message}");
            }
        }
        public async Task HandleJoinGroup(int msgId, string requestId, int groupId, bool accept)
        {
            var msg = _dbContext.Messages.FirstOrDefault(a => a.Id == msgId);
            if (msg == null)
            {
                Clients.Caller.showError("message not exist");
                return;

            }
            var group = _dbContext.ChatGroups
                  .Include(g => g.Members) // 加载群成员，避免重复查询
                  .FirstOrDefault(g => g.Id == groupId);
            if (group == null)
            {
                Clients.Caller.showError("This group chat does not exist or has been disbanded.");
                return;

            }
            var isAlreadyMember = group.Members.Any(m => m.UserId == requestId);
            if (isAlreadyMember)
            {
                Clients.Caller.showError("You have already joined this group chat. There is no need to join it again.");
                msg.IsHandled = true;
                // 5. 保存数据库
                await _dbContext.SaveChangesAsync();
                return;
            }
            else if (accept)
            {
                group.Members.Add(new GroupMember
                {
                    UserId = requestId,

                });
            }

            var sysSend = _dbContext.Users.FirstOrDefault(a => a.Name == "MessageAssistant");
            var senderName = sysSend.Name;

            var userName = GetUserName(requestId);
            //由群聊助手发送给群主一条消息
            // 构造与前端接收字段完全匹配的消息对象
            var content = $"{group.Owner.Name}  {(accept ? "Accept" : "Refuse")} you join the group chat.：{group.Name}";
            var receiverId = requestId;
            if (msg.IsGroupInvite)
            {
                content = $"{userName}  {(accept ? "Accept" : "Refuse")} to join the group chat.：{group.Name}";
                receiverId = group.OwnerId;               
            }
            await _messageService.SendPrivateMessage(sysSend.Id, receiverId, content, true, requestId, groupId, true);

            var messageDto = new
            {
                SenderId = sysSend.Id,       // 前端用msg.SenderId判断聊天对象
                SenderName = senderName,        // 前端显示的发送者名称
                UserId = CurrentUserId,
                UserName = userName,
                Content = content,      // 消息内容
                SendTime = DateTime.Now,      // 前端用于时间显示
                IsOwnMessage = false,           // 接收方看到的是"他人消息"
                IsGroupApply = true,
                IsGroupInvite = true,
                GroupId = groupId,
                GroupName = group.Name,
                IsHandled = true,
            };

            // 推送给接收者（使用固定格式的用户组）
            Clients.Group($"User_{receiverId}").receivePrivateMessage(messageDto);

            msg.IsHandled = true;
            // 5. 保存数据库
            await _dbContext.SaveChangesAsync();

        }

        public async Task RemoveMember(int groupId, string userId)
        {
            var group = _dbContext.ChatGroups.FirstOrDefault(a => a.Id == groupId);
            if (group == null)
            {
                Clients.Caller.showError("group not exist");
                return;
            }
            var sysSend = _dbContext.Users.FirstOrDefault(a => a.Name == "MessageAssistant");
            var senderName = sysSend.Name;

            var userName = GetUserName(userId);
            var content = $"You have been removed from the group chat: （{group.Name}）";
            var msg = await _messageService.SendPrivateMessage(sysSend.Id, userId, content, true, userId, groupId, true, true);

            var messageDto = new
            {
                Id = msg.Id,
                SenderId = sysSend.Id,       // 前端用msg.SenderId判断聊天对象
                SenderName = senderName,        // 前端显示的发送者名称
                UserId = userId,
                UserName = userName,
                Content = content,      // 消息内容
                SendTime = DateTime.Now,      // 前端用于时间显示
                IsOwnMessage = false,           // 接收方看到的是"他人消息"
                IsGroupApply = true,
                IsGroupInvite = true,
                GroupId = groupId,
                GroupName = group.Name,
            };

            // 推送给接收者（使用固定格式的用户组）
            Clients.Group($"User_{userId}").receivePrivateMessage(messageDto);

        }
        /// <summary>
        /// 发送群聊消息（修复：群聊组命名与加入时一致）
        /// </summary>
        public async Task SendGroupMessage(int groupId, string content)
        {
            if (string.IsNullOrEmpty(CurrentUserId))
            {
                Clients.Caller.showError("not login");
                return;
            }

            try
            {
                // 验证用户是否在群内（关键：防止非群成员发消息）
                var isInGroup = GetUserGroupIds(CurrentUserId).Contains(groupId);
                if (!isInGroup)
                {
                    Clients.Caller.showError("You are not in this group chat, so you cannot send messages.");
                    return;
                }

                // 保存消息到数据库
                var message = await _messageService.SendGroupMessage(CurrentUserId, groupId, content);
                var senderName = GetUserName(CurrentUserId);

                // 构造与前端接收字段匹配的消息对象
                var messageDto = new
                {
                    GroupId = groupId,              // 前端用msg.GroupId判断当前群聊
                    SenderId = CurrentUserId,
                    SenderName = senderName,
                    Content = message.Content,
                    SendTime = message.SentAt,
                    IsOwnMessage = false
                };

                // 推送给群内所有成员（使用固定格式的群聊组：Group_{groupId}）
                Clients.Group($"Group_{groupId}").receiveGroupMessage(messageDto);

                // 推送给发送者自己
                Clients.Caller.receiveGroupMessage(new
                {
                    messageDto.GroupId,
                    messageDto.SenderId,
                    messageDto.SenderName,
                    messageDto.Content,
                    messageDto.SendTime,
                    IsOwnMessage = true
                });
            }
            catch (Exception ex)
            {
                Clients.Caller.showError($"send failed：{ex.Message}");
            }
        }
        #endregion

        #region 群聊加入/离开（修复：组名格式统一）
        /// <summary>
        /// 加入群聊组（与前端joinGroup调用匹配）
        /// </summary>
        public void JoinGroup(string groupKey)
        {
            if (string.IsNullOrEmpty(CurrentUserId) || string.IsNullOrEmpty(groupKey))
                return;

            // 无需拼接，直接使用前端传的组名（如 "Group_123"）
            Groups.Add(Context.ConnectionId, groupKey);
        }


      
        private List<string> GetUserGroupKeys(string userId)
        {
            using (var db = new AlumniNetworkingPlatformContext())
            {
                var groupIds = db.GroupMembers
              .Where(m => m.UserId == userId)
              .Select(m => m.GroupId) // 只查 GroupId，不做格式化
              .ToList(); // 执行 SQL 查询，数据加载到内存

                // 步骤2：在内存中格式化组名（此时可用 string.Format 或字符串拼接）
                return groupIds
                    .Select(id => $"Group_{id}") // 推荐用 C# 字符串插值，更简洁
                                                 // .Select(id => string.Format("Group_{0}", id)) // 也可以，此时在内存中执行
                    .ToList();
            }
        }

        /// <summary>
        /// 离开群聊组
        /// </summary>
        public void LeaveGroup(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return;

            var groupName = $"Group_{groupId}";
            Groups.Remove(Context.ConnectionId, groupName);
        }
        #endregion

        #region 正在输入提示（修复：与前端接收方法匹配）
        public void ShowTyping(string targetId, string senderName)
        {
            if (string.IsNullOrEmpty(targetId) || string.IsNullOrEmpty(senderName))
                return;

            // 私聊：推送给目标用户
            if (targetId.StartsWith("User_"))
            {
                Clients.Group(targetId).showTyping(senderName);
            }
            // 群聊：推送给群内所有成员
            else if (targetId.StartsWith("Group_"))
            {
                Clients.Group(targetId).showTyping(senderName);
            }
        }
        #endregion

        #region 辅助方法（修复：数据库上下文一致性）
        // 获取用户所在的群聊ID列表
        private List<int> GetUserGroupIds(string userId)
        {
            using (var db = new AlumniNetworkingPlatformContext()) // 使用与项目一致的上下文
            {
                return db.GroupMembers
                    .Where(m => m.UserId == userId)
                    .Select(m => m.GroupId) // 注意：字段名与模型一致（可能之前是GroupId）
                    .ToList();
            }
        }

        // 获取用户名（优先显示Name，无则显示Email）
        private string GetUserName(string userId)
        {
            using (var db = new AlumniNetworkingPlatformContext())
            {
                var user = db.Users.Find(userId);
                return user?.Name ?? user?.Email ?? "未知用户";
            }
        }

        // 获取群聊名称
        private string GetGroupName(int groupId)
        {
            using (var db = new AlumniNetworkingPlatformContext())
            {
                return db.ChatGroups.Find(groupId)?.Name ?? "未知群聊";
            }
        }
        #endregion
    }
}
