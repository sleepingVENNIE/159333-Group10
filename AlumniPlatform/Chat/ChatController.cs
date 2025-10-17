using AlumniPlatform.Chat;
using System;
using System.Threading.Tasks;
using System.Web.Http;


namespace AlumniPlatform.Controllers
{
    [RoutePrefix("api/chat")]
    public class ChatController : ApiController
    {
        private readonly MessageService _messageService;

        public ChatController()
        {
            _messageService = new MessageService(); // 实际项目建议用 DI 注入
        }

        /// <summary>
        /// 获取私聊历史消息
        /// </summary>
        [HttpGet]
        [Route("private/{contactId}")]
        public async Task<IHttpActionResult> GetPrivateMessages(string contactId, int page = 1, int pageSize = 20)
        {
            try
            {
                var messages = await _messageService.GetPrivateMessages(contactId, page, pageSize);
                return Ok(messages);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// 获取群聊历史消息
        /// </summary>
        [HttpGet]
        [Route("group/{groupId}")]
        public async Task<IHttpActionResult> GetGroupMessages(int groupId, int page = 1, int pageSize = 20)
        {
            try
            {
                var messages = await _messageService.GetGroupMessages(groupId, page, pageSize);
                return Ok(messages);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// 获取未读消息数量
        /// </summary>
        [HttpGet]
        [Route("unread/count")]
        public async Task<IHttpActionResult> GetUnreadCount()
        {
            try
            {
                var count = await _messageService.GetUnreadMessageCount();
                return Ok(count);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// 标记消息为已读
        /// </summary>
        [HttpPost]
        [Route("messages/{messageId}/read")]
        public async Task<IHttpActionResult> MarkAsRead(int messageId)
        {
            try
            {
                // 实际项目中需验证消息归属
              //  await _messageService.MarkMessagesAsRead(messageId);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}