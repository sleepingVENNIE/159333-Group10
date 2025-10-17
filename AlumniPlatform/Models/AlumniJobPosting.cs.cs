using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlumniPlatform.Models
{
    public class AlumniJobPosting
    {
        [Key]
        public int Id { get; set; }

        // 显式外键 —— 类型必须和 ApplicationUser.Id 的类型一致（Identity 默认是 string）
        [Required]
        [StringLength(128)]
        public string AlumniId { get; set; }

        [ForeignKey("AlumniId")]
        public virtual ApplicationUser Alumni { get; set; }   // 导航属性：发布该职位的校友

        [Required]
        [StringLength(200)]
        public string Position { get; set; }     // 职位

        [Required]
        [StringLength(200)]
        public string CompanyName { get; set; }  // 公司名称

        [StringLength(200)]
        public string Industry { get; set; }  // 行业

        [Required]
        [StringLength(200)]
        public string Title { get; set; }  // 标题

        [StringLength(100)]
        public string Type { get; set; }  // 工作类型（Full-time / Part-time 等）

        [Required]
        [DataType(DataType.MultilineText)]
        [StringLength(4000)]
        public string JobDescription { get; set; }   // 工作描述

        [StringLength(100)]
        public string Salary { get; set; }       // 薪资待遇

        // 一个招聘职位可以有多个求职申请
        public virtual ICollection<JobApplication> Applications { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime PostedDate { get; set; } = DateTime.Now; // 发布时间
    }
}
