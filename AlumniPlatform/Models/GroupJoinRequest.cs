using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AlumniPlatform.Models
{
    public class GroupJoinRequest
    {
        public int Id { get; set; }

        public int GroupId { get; set; }
        public virtual ChatGroup Group { get; set; }

        public string ApplicantId { get; set; }    // 申请人
        public virtual ApplicationUser Applicant { get; set; }

        public DateTime AppliedAt { get; set; } = DateTime.Now;
        //public string Status { get; set; } = "Pending"; // Pending/Approved/Rejected
        public JoinRequestStatus Status { get; set; } = JoinRequestStatus.Pending;
    }
}