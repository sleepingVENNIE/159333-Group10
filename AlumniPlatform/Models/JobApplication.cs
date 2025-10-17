using AlumniPlatform.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlumniPlatform.Models
{
    public class JobApplication
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AlumniJobPostingId { get; set; }

        [ForeignKey("AlumniJobPostingId")]
        public virtual AlumniJobPosting AlumniJobPosting { get; set; }

        [Required]
        [StringLength(128)]
        public string StudentId { get; set; }

        [ForeignKey("StudentId")]
        public virtual ApplicationUser Student { get; set; }

        [Required]
        [StringLength(4000)]
        [DataType(DataType.MultilineText)]
        public string ApplicationContent { get; set; } // 申请内容，如自荐信

        [Required]
        [StringLength(255)]
        public string ResumePath { get; set; } // 简历文件路径


        [Required]
        [DataType(DataType.DateTime)]
        public DateTime ApplicationDate { get; set; } = DateTime.Now; // 申请时间
    }
}