using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using AlumniPlatform.Models.user;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;

namespace AlumniPlatform.Models
{
    // 可以通过将更多属性添加到 ApplicationUser 类来为用户添加配置文件数据，请访问 https://go.microsoft.com/fwlink/?LinkID=317594 了解详细信息。
    public class ApplicationUser : IdentityUser
    {
        // 添加自定义属性
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Location { get; set; }
        public string Bio { get; set; }
        public string ProfilePictureUrl { get; set; }
        public int? UniversitycampusID { get; set; }
        public int? GraduationYear { get; set; }
        public virtual Universitycampus Universitycampus { get; set; }

        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
        public virtual ICollection<Message> ReceivedMessages { get; set; } = new List<Message>();
        public virtual ICollection<GroupMember> GroupMemberships { get; set; } = new List<GroupMember>();
        public virtual ICollection<AlumniJobPosting> JobPostings { get; set; } = new List<AlumniJobPosting>();
        public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
        public async Task<ClaimsIdentity> GenerateUserIdentityAsync(UserManager<ApplicationUser> manager)
        {
            // 请注意，authenticationType 必须与 CookieAuthenticationOptions.AuthenticationType 中定义的相应项匹配
            if (this.SecurityStamp==null)
            {

                this.SecurityStamp = "";
            }
            var userIdentity = await manager.CreateIdentityAsync(this, DefaultAuthenticationTypes.ApplicationCookie);
            // 在此处添加自定义用户声明
            return userIdentity;
        }

        public string GetRole()
        {
            var student = this is Student;
            if (student)
            {
                return "student";
            }
            var alumni = this is Alumni;
            if (alumni)
            {
                return "alumni";
            }
            var admin = this is Admin;
            if (admin)
            {
                return "admin";
            }
            return "";
        }
    }
}