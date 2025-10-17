using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Principal;
using System.Web;
using System.Data.Entity;
using AlumniPlatform.Models; // 包含ApplicationUser、ChatGroup、Message
using Microsoft.AspNet.Identity;
using System.Security.Claims;

namespace AlumniPlatform.Chat
{
    public class MessageService : IDisposable
    {
        // 使用项目统一数据库上下文，确保实体关联正确
        private AlumniNetworkingPlatformContext _dbContext;
        private readonly IPrincipal _currentUser;
        private string _explicitUserId; // SignalR场景：显式传入用户ID
        private bool _disposed = false;

        #region 构造函数（多场景适配，确保上下文初始化正确）
        /// <summary>
        /// 无参构造（普通HTTP请求，从HttpContext获取用户）
        /// </summary>
        public MessageService()
        {
            _dbContext = new AlumniNetworkingPlatformContext();
            _currentUser = HttpContext.Current?.User;
        }

        /// <summary>
        /// 显式传用户ID构造（SignalR专用，避免HttpContext依赖）
        /// </summary>
        public MessageService(string currentUserId)
        {
            _dbContext = new AlumniNetworkingPlatformContext();
            _explicitUserId = currentUserId;
        }

        /// <summary>
        /// 依赖注入构造（测试/扩展场景，外部传入上下文和用户）
        /// </summary>
        public MessageService(AlumniNetworkingPlatformContext dbContext, IPrincipal currentUser)
        {
            _dbContext = dbContext ?? new AlumniNetworkingPlatformContext();
            _currentUser = currentUser;
        }
        #endregion

        #region 核心：当前用户ID获取（优先级：显式传入 > HttpContext）
        private string CurrentUserId
        {
            get
            {
                // 1. 优先使用SignalR传入的用户ID（避免HttpContext为空问题）
                if (!string.IsNullOrEmpty(_explicitUserId))
                    return _explicitUserId;

                // 2. 普通HTTP请求：从ClaimsIdentity提取用户ID（ASP.NET Identity标准）
                if (_currentUser?.Identity.IsAuthenticated ?? false)
                {
                    var claimsIdentity = _currentUser.Identity as ClaimsIdentity;
                    return claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
                }

                return "";
            }
        }
        #endregion

        #region 发送消息（严格匹配Message实体关联逻辑）
        /// <summary>
        /// 发送私聊消息（ChatHub专用，显式传发送者ID）
        /// </summary>
        /// <param name="senderId">发送者ID（避免依赖CurrentUserId）</param>
        /// <param name="receiverId">接收者ID（关联Message.Receiver）</param>
        /// <param name="content">消息内容</param>
        public async Task<Message> SendPrivateMessage(string senderId, string receiverId, string content, bool IsGroupApply=false,string userid=null,int?groupId=null,bool ishandled=false,bool IsGroupInvite =false)
        {
            // 1. 基础参数校验
            var actualSenderId = !string.IsNullOrEmpty(senderId) ? senderId : CurrentUserId;
            if (string.IsNullOrEmpty(actualSenderId))
                throw new UnauthorizedAccessException("用户未登录，无法发送消息");
            if (string.IsNullOrEmpty(receiverId))
                throw new ArgumentNullException(nameof(receiverId), "接收者ID不能为空");
            if (string.IsNullOrWhiteSpace(content))
                throw new ArgumentException("消息内容不能为空或仅空格", nameof(content));

            // 2. 验证发送者/接收者存在（关联ApplicationUser，避免外键异常）
            var senderExists = await _dbContext.Users.AnyAsync(u => u.Id == actualSenderId);
            var receiverExists = await _dbContext.Users.AnyAsync(u => u.Id == receiverId);
            if (!senderExists)
                throw new KeyNotFoundException($"发送者ID不存在：{actualSenderId}");
            if (!receiverExists)
                throw new KeyNotFoundException($"接收者ID不存在：{receiverId}");

            // 3. 构造私聊消息（严格匹配Message实体：ReceiverId有值，GroupId为null）
            var message = new Message
            {
                SenderId = actualSenderId,
                ReceiverId = receiverId,
                UserId= userid,
                Content = content,
                SentAt = DateTime.Now,
                IsRead = false,
                IsGroupApply= IsGroupApply,
                IsGroupInvite= IsGroupInvite,
                GroupId = groupId, // 私聊时群聊ID为空
                // 导航属性无需手动赋值（EF会自动通过外键关联）
                IsHandled= ishandled,
                Sender = null,
                Receiver = null,
                Group = null
            };

            // 4. 保存到数据库
            _dbContext.Messages.Add(message);
            await _dbContext.SaveChangesAsync();

            return message;
        }

        /// <summary>
        /// 发送私聊消息（默认重载，使用当前用户为发送者）
        /// </summary>
        public async Task<Message> SendPrivateMessage(string receiverId, string content)
        {
            return await SendPrivateMessage(CurrentUserId, receiverId, content);
        }

        /// <summary>
        /// 发送群聊消息（ChatHub专用，显式传发送者ID）
        /// </summary>
        /// <param name="senderId">发送者ID</param>
        /// <param name="groupId">群聊ID（关联Message.Group）</param>
        /// <param name="content">消息内容</param>
        public async Task<Message> SendGroupMessage(string senderId, int groupId, string content)
        {
            // 1. 基础参数校验
            var actualSenderId = !string.IsNullOrEmpty(senderId) ? senderId : CurrentUserId;
            if (string.IsNullOrEmpty(actualSenderId))
                throw new UnauthorizedAccessException("用户未登录，无法发送消息");
            if (string.IsNullOrWhiteSpace(content))
                throw new ArgumentException("消息内容不能为空或仅空格", nameof(content));

            // 2. 验证群聊存在 + 发送者是群成员（避免非成员发消息）
            var group = await _dbContext.ChatGroups
                .Include(g => g.Members) // 预加载群成员，避免二次查询
                .FirstOrDefaultAsync(g => g.Id == groupId);
            if (group == null)
                throw new KeyNotFoundException($"群聊不存在：ID={groupId}");
            if (!group.Members.Any(m => m.UserId == actualSenderId))
                throw new InvalidOperationException("您不是该群聊成员，无法发送消息");

            // 3. 构造群聊消息（严格匹配Message实体：GroupId有值，ReceiverId为null）
            var message = new Message
            {
                SenderId = actualSenderId,
                GroupId = groupId,
                Content = content,
                SentAt = DateTime.Now,
                IsRead = false,
                ReceiverId = null, // 群聊时接收者ID为空
                // 导航属性无需手动赋值
                Sender = null,
                Receiver = null,
                Group = null
            };

            // 4. 保存到数据库
            _dbContext.Messages.Add(message);
            await _dbContext.SaveChangesAsync();

            return message;
        }

        /// <summary>
        /// 发送群聊消息（默认重载，使用当前用户为发送者）
        /// </summary>
        public async Task<Message> SendGroupMessage(int groupId, string content)
        {
            return await SendGroupMessage(CurrentUserId, groupId, content);
        }
        #endregion

        #region 获取历史消息（匹配前端loadHistory需求，包含导航属性）
        /// <summary>
        /// 获取私聊历史消息（分页，包含发送者信息）
        /// </summary>
        /// <param name="contactId">聊天对象ID（对方用户ID）</param>
        /// <param name="page">页码（默认第1页）</param>
        /// <param name="pageSize">每页条数（默认50条）</param>
        public async Task<List<MessageViewModel>> GetPrivateMessages(string contactId, int page = 1, int pageSize = 50)
        {
            // 1. 权限校验
            if (string.IsNullOrEmpty(CurrentUserId))
                throw new UnauthorizedAccessException("用户未登录，无法查看消息");
            if (string.IsNullOrEmpty(contactId))
                throw new ArgumentNullException(nameof(contactId), "聊天对象ID不能为空");

            // 2. 分页计算（跳过前N条，取pageSize条）
            var skipCount = (page - 1) * pageSize;
            if (skipCount < 0) skipCount = 0; // 避免页码为0时出现负数

            // 3. 查询双向消息（当前用户 ↔ 聊天对象）+ 预加载发送者导航属性
            var messages = await _dbContext.Messages
                .Where(m =>
                    // 自己发的消息（接收者是对方）
                    (m.SenderId == CurrentUserId && m.ReceiverId == contactId) ||
                    // 对方发的消息（发送者是对方）
                    (m.SenderId == contactId && m.ReceiverId == CurrentUserId)
                )
                //.Where(a=>!a.IsHandled)
                .OrderByDescending(m => m.SentAt) // 倒序：最新消息在后
                .Skip(skipCount)
                .Take(pageSize)
                .Include(m => m.Sender) // 预加载发送者信息（避免导航属性为空）
                .ToListAsync();

            // 4. 调整顺序为正序（前端按时间先后显示）
            messages.Reverse();

            // 5. 标记对方发送的未读消息为已读
            await MarkPrivateUnreadAsRead(contactId);

            // 6. 转换为前端视图模型（隐藏数据库字段，仅返回需要的信息）
            return messages.Select(m => new MessageViewModel
            {
                Id=m.Id,
                IsOwnMessage = m.SenderId == CurrentUserId, // 是否自己发送的消息
                Content = m.Content,                        // 消息内容
                SenderName = GetSenderName(m.Sender),       // 发送者名称（处理空值）
                SendTime = m.SentAt  ,                       // 发送时间（与前端匹配）
                IsGroupApply=m.IsGroupApply,
                IsHandled=m.IsHandled,
                UserId =m.UserId,
                UserName=m.User?.Name,
                GroupId=m.GroupId,
                GroupName=m.Group?.Name
            }).ToList();
        }

        /// <summary>
        /// 获取群聊历史消息（分页，包含发送者信息）
        /// </summary>
        /// <param name="groupId">群聊ID</param>
        /// <param name="page">页码</param>
        /// <param name="pageSize">每页条数</param>
        public async Task<List<GroupMessageViewModel>> GetGroupMessages(int groupId, int page = 1, int pageSize = 50)
        {
            // 1. 权限校验
            if (string.IsNullOrEmpty(CurrentUserId))
                throw new UnauthorizedAccessException("用户未登录，无法查看消息");

            // 2. 验证用户是群成员（避免非成员查看群消息）
            var isMember = await _dbContext.GroupMembers
                .AnyAsync(m => m.GroupId == groupId && m.UserId == CurrentUserId);
            if (!isMember)
                throw new InvalidOperationException("您不是该群聊成员，无权查看消息");

            // 3. 分页计算
            var skipCount = (page - 1) * pageSize;
            if (skipCount < 0) skipCount = 0;

            // 4. 查询群聊消息 + 预加载发送者导航属性
            var messages = await _dbContext.Messages
                .Where(m => m.GroupId == groupId&&!m.IsGroupApply) // 仅查询该群的消息
                .OrderByDescending(m => m.SentAt)
                .Skip(skipCount)
                .Take(pageSize)
                .Include(m => m.Sender) // 确保发送者信息不为空
                .ToListAsync();

            // 5. 调整为正序
            messages.Reverse();

            // 6. 标记群消息已读（基于GroupMembers的LastReadTime，需实体支持）
            await MarkGroupUnreadAsRead(groupId);

            // 7. 转换为前端视图模型
            return messages.Select(m => new GroupMessageViewModel
            {
                IsOwnMessage = m.SenderId == CurrentUserId,
                Content = m.Content,
                SenderName = GetSenderName(m.Sender),
                SendTime = m.SentAt,
                GroupId = groupId // 前端用于匹配当前群聊
            }).ToList();
        }
        #endregion

        #region 消息已读标记（严格匹配Message实体的IsRead字段）
        /// <summary>
        /// 标记私聊中对方发送的未读消息为已读
        /// </summary>
        private async Task MarkPrivateUnreadAsRead(string contactId)
        {
            var unreadMessages = await _dbContext.Messages
                .Where(m =>
                    m.ReceiverId == CurrentUserId && // 自己是接收者
                    m.SenderId == contactId &&       // 对方是发送者
                    !m.IsRead                         // 未读状态
                )
                .ToListAsync();

            if (unreadMessages.Any())
            {
                foreach (var msg in unreadMessages)
                {
                    msg.IsRead = true; // 更新IsRead字段
                }
                await _dbContext.SaveChangesAsync();
            }
        }

        /// <summary>
        /// 标记群聊中未读消息为已读（基于GroupMembers的LastReadTime）
        /// </summary>
        /// <remarks>需确保GroupMember实体有LastReadTime字段</remarks>
        private async Task MarkGroupUnreadAsRead(int groupId)
        {
            var userGroup = await _dbContext.GroupMembers
                .FirstOrDefaultAsync(m =>
                    m.GroupId == groupId &&
                    m.UserId == CurrentUserId
                );

            if (userGroup != null)
            {
                // 更新最后阅读时间（后续通过该时间判断未读消息）
               // userGroup.LastReadTime = DateTime.Now;
                await _dbContext.SaveChangesAsync();
            }
        }

        /// <summary>
        /// 获取当前用户未读消息总数（私聊+群聊）
        /// </summary>
        public async Task<int> GetUnreadMessageCount()
        {
            if (string.IsNullOrEmpty(CurrentUserId))
                return 0;

            // 1. 私聊未读数量（自己是接收者，未读）
            var privateUnread = await _dbContext.Messages
                .CountAsync(m =>
                    m.ReceiverId == CurrentUserId &&
                    !m.IsRead
                );

            // 2. 群聊未读数量（群消息时间晚于最后阅读时间）
            var groupUnread = await _dbContext.GroupMembers
                .Where(m =>
                    m.UserId == CurrentUserId 
                   // m.LastReadTime.HasValue // 确保有阅读记录
                )
                .SelectMany(m => _dbContext.Messages
                    .Where(msg =>
                        msg.GroupId == m.GroupId &&
                         
                        !msg.IsRead
                    )
                )
                .CountAsync();

            return privateUnread + groupUnread;
        }
        #endregion

        #region 辅助方法（处理导航属性空值，避免前端显示异常）
        /// <summary>
        /// 获取发送者名称（优先显示Name，无则显示Email，避免空值）
        /// </summary>
        private string GetSenderName(ApplicationUser sender)
        {
            if (sender == null)
                return "未知用户";

            // 优先使用用户的Name字段，无则用Email（适配ApplicationUser实体）
            return !string.IsNullOrEmpty(sender.Name) ? sender.Name : sender.Email;
        }
        #endregion

        #region 资源释放（避免数据库连接泄漏）
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            // 释放数据库上下文（EF上下文需手动释放）
            if (disposing && _dbContext != null)
            {
                _dbContext.Dispose();
                _dbContext = null;
            }

            _disposed = true;
        }

        ~MessageService()
        {
            Dispose(false);
        }
        #endregion
    }

    #region 前端视图模型（与前端接收字段完全对齐，无冗余）
    /// <summary>
    /// 私聊消息视图模型（前端renderMessage所需字段）
    /// </summary>
    public class MessageViewModel
    {
        public int Id { get; set; }
        public bool IsOwnMessage { get; set; } // 是否自己的消息
        public string Content { get; set; }    // 消息内容
        public string SenderName { get; set; } // 发送者名称
        public DateTime SendTime { get; set; } // 发送时间

        public bool IsGroupApply { get; set; }
        public bool IsGroupInvite { get; set; }
        
        public bool IsHandled { get; set; }
        public string UserId { get; set; }

        public string UserName { get; set; }
        public int? GroupId { get; set; }

        public string GroupName { get; set; }
    }

    /// <summary>
    /// 群聊消息视图模型
    /// </summary>
    public class GroupMessageViewModel
    {
        public bool IsOwnMessage { get; set; }
        public string Content { get; set; }
        public string SenderName { get; set; }
        public DateTime SendTime { get; set; }
        // 保留 GroupId 供前端判断，但前端渲染无需传递
        public int GroupId { get; set; }
    }
    #endregion
}