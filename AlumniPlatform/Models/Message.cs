using AlumniPlatform.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

public class Message
{
    public int Id { get; set; }

    // 发送者（必填）
    public string SenderId { get; set; }
    public virtual ApplicationUser Sender { get; set; }

    // 接收者（如果是私聊才有，群聊时为空）
    public string ReceiverId { get; set; }
    public virtual ApplicationUser Receiver { get; set; }

    // 群聊（如果是群聊才有，私聊时为空）
    public int? GroupId { get; set; }
    public virtual ChatGroup Group { get; set; }

    // 消息内容
    public string Content { get; set; }

    // 发送时间
    public DateTime SentAt { get; set; }

    // 是否已读
    public bool IsRead { get; set; }
    /// <summary>
    /// 申请加入群聊
    /// </summary>
    public bool IsGroupApply { get; set; }

    /// <summary>
    /// 邀请加入群聊
    /// </summary>
    public bool IsGroupInvite { get; set; }

    public bool IsHandled { get; set; }

    public string UserId { get; set; }
    public virtual ApplicationUser User { get; set; }
}
