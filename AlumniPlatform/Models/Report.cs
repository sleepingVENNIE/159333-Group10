using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AlumniPlatform.Models
{
    public class Report
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string ReporterId { get; set; }   // 举报人（学生或校友）
        [ForeignKey("ReporterId")]
        public virtual ApplicationUser Reporter { get; set; }

        public string ReportedUserId { get; set; }  // 被举报的用户（学生/校友）
        [ForeignKey("ReportedUserId")]
        public virtual ApplicationUser ReportedUser { get; set; }

        public int? EventId { get; set; }   // 举报相关的活动（可选）
        [ForeignKey("EventId")]
        public virtual Event Event { get; set; }


        public int? JobId { get; set; }   // 举报相关的职位（可选）
        [ForeignKey("JobId")]
        public virtual AlumniJobPosting Job { get; set; }




        [Required]
        [DataType(DataType.MultilineText)]
        public string Reason { get; set; }   // 举报原因

        public bool IsReviewed { get; set; } = false; // 管理员是否已审核

        [DataType(DataType.DateTime)]
        public DateTime ReportedDate { get; set; } = DateTime.Now;
    }
}
