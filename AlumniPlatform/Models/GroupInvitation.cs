using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AlumniPlatform.Models
{
    public class GroupInvitation
    {
        public int Id { get; set; }

        public int GroupId { get; set; }
        public virtual ChatGroup Group { get; set; }

        public string InviterId { get; set; }      // 邀请人
        public virtual ApplicationUser Inviter { get; set; }

        public string InviteeId { get; set; }      // 被邀请人
        public virtual ApplicationUser Invitee { get; set; }

        public DateTime InvitedAt { get; set; } = DateTime.Now;
        //public string Status { get; set; } = "Pending"; // Pending/Accepted/Rejected
        public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    }
}