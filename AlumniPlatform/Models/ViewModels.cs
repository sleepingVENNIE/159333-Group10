using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Microsoft.AspNet.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
namespace AlumniPlatform.Models
{
    public class EventRegistrationViewModel
    {
        public string Title { get; set; }
        public int EventId { get; set; } // 活动ID

        [Required(ErrorMessage = "The name cannot be blank")]
        [Display(Name = "Name")]
        public string Name { get; set; } // 报名人姓名

        [Required(ErrorMessage = "The email address cannot be empty")]
        [EmailAddress(ErrorMessage = "Please enter a valid email format")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } // 报名人邮箱
    }
}