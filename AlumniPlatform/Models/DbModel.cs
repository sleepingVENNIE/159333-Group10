using AlumniPlatform.Models.user;
using Microsoft.AspNet.Identity.EntityFramework;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using System.Data.Entity.Infrastructure.Annotations;
using System.Linq;
using System.Web;

namespace AlumniPlatform.Models
{
    public class AlumniNetworkingPlatformContext : IdentityDbContext<ApplicationUser>
    {
        public AlumniNetworkingPlatformContext()
        {
            // 确保延迟加载启用（默认是 true，若被手动关闭需重新开启）
          //  this.Configuration.LazyLoadingEnabled = true;
        }
        public static AlumniNetworkingPlatformContext Create()
        {
            return new AlumniNetworkingPlatformContext();
        }
        // 原有DbSets
        public DbSet<Student> Students { get; set; }
        public DbSet<Alumni> Alumni { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Universitycampus> Universitycampuses { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<EventAttendance> EventAttendances { get; set; }
        public DbSet<EventRegistration> EventRegistrations { get; set; }
        public DbSet<Mentorship> Mentorships { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<ChatGroup> ChatGroups { get; set; }
        public DbSet<GroupMember> GroupMembers { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<AlumniJobPosting> AlumniJobPostings { get; set; }
        public DbSet<JobApplication> JobApplications { get; set; }
        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 配置TPH继承映射
            modelBuilder.Entity<ApplicationUser>().ToTable("AspNetUsers");
            modelBuilder.Entity<Student>().ToTable("Students");
            modelBuilder.Entity<Alumni>().ToTable("Alumni");
            modelBuilder.Entity<Admin>().ToTable("Admins");

            // 配置关系
            //modelBuilder.Entity<ApplicationUser>()
            //    .HasOptional(u => u.Universitycampus)
            //    .WithMany(c => c.Users)
            //    .HasForeignKey(u => u.UniversitycampusID);

            ConfigureAlumniJobPosting(modelBuilder);

            modelBuilder.Entity<ApplicationUser>()
       .HasOptional(u => u.Universitycampus)
       .WithMany(c => c.Users) 
       // 确保Universitycampus类中有public ICollection<ApplicationUser> Users { get; set; }
       .HasForeignKey(u => u.UniversitycampusID)
       .WillCascadeOnDelete(false); // 避免删除校园时级联删除用户

            // 配置EventAttendance的复合主键
            modelBuilder.Entity<EventAttendance>()
                .HasKey(ea => new { ea.EventId, ea.UserId });

            // 配置EventAttendance与Event的关系
            modelBuilder.Entity<EventAttendance>()
                .HasRequired(ea => ea.Event)
                .WithMany(e => e.Attendances)
                .HasForeignKey(ea => ea.EventId);

            // 配置EventAttendance与ApplicationUser的关系
            modelBuilder.Entity<EventAttendance>()
                .HasRequired(ea => ea.User)
                .WithMany()
                .HasForeignKey(ea => ea.UserId);

            // 配置EventRegistration的复合主键
            modelBuilder.Entity<EventRegistration>()
                .HasKey(ea => new { ea.EventId, ea.UserId });

            // 配置EventRegistration与Event的关系
            modelBuilder.Entity<EventRegistration>()
                .HasRequired(ea => ea.Event)
                .WithMany(e => e.Registrations)
                .HasForeignKey(ea => ea.EventId);

            // 配置EventRegistration与ApplicationUser的关系
            modelBuilder.Entity<EventRegistration>()
                .HasRequired(ea => ea.User)
                .WithMany()
                .HasForeignKey(ea => ea.UserId);



            // 1. 配置 Message 实体
            ConfigureMessage(modelBuilder);

            // 2. 配置 GroupMember 实体
            ConfigureGroupMember(modelBuilder);

            // 3. 配置 ChatGroup 实体
            ConfigureChatGroup(modelBuilder);
        }

        // 配置 Message 实体
        private void ConfigureMessage(DbModelBuilder modelBuilder)
        {
            // 主键
            modelBuilder.Entity<Message>()
                .HasKey(m => m.Id);

            //  Sender 导航属性（必填）
            modelBuilder.Entity<Message>()
                .HasRequired(m => m.Sender) // 发送者是必需的
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .WillCascadeOnDelete(false); // 禁用级联删除

            // Receiver 导航属性（私聊用，可选）
            modelBuilder.Entity<Message>()
                .HasOptional(m => m.Receiver) // 接收者是可选的（群聊时为 null）
                .WithMany(u => u.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<Message>()
               .HasOptional(m => m.User) // 接收者是可选的（群聊时为 null）
               .WithMany()
               .HasForeignKey(m => m.UserId)
               .WillCascadeOnDelete(false);

            // Group 导航属性（群聊用，可选）
            modelBuilder.Entity<Message>()
                .HasOptional(m => m.Group) // 群聊是可选的（私聊时为 null）
                .WithMany(g => g.Messages)
                .HasForeignKey(m => m.GroupId)
                .WillCascadeOnDelete(true); // 群聊删除时，消息也删除

            // 索引配置（EF6 通过 [Index] 特性或 Fluent API 配置）
            modelBuilder.Entity<Message>()
                .Property(m => m.SenderId)
                .HasColumnAnnotation("Index", new IndexAnnotation(new IndexAttribute("IX_Message_SenderReceiver", 1)));
            modelBuilder.Entity<Message>()
                .Property(m => m.ReceiverId)
                .HasColumnAnnotation("Index", new IndexAnnotation(new IndexAttribute("IX_Message_SenderReceiver", 2)));
            modelBuilder.Entity<Message>()
                .Property(m => m.SentAt)
                .HasColumnAnnotation("Index", new IndexAnnotation(new IndexAttribute("IX_Message_SenderReceiver", 3)));

            modelBuilder.Entity<Message>()
                .Property(m => m.GroupId)
                .HasColumnAnnotation("Index", new IndexAnnotation(new IndexAttribute("IX_Message_Group", 1)));
            modelBuilder.Entity<Message>()
                .Property(m => m.SentAt)
                .HasColumnAnnotation("Index", new IndexAnnotation(new IndexAttribute("IX_Message_Group", 2)));
        }

        // 配置 GroupMember 实体
        private void ConfigureGroupMember(DbModelBuilder modelBuilder)
        {
            // 主键
            modelBuilder.Entity<GroupMember>()
                .HasKey(gm => gm.Id);

            // 与 ChatGroup 的关系
            modelBuilder.Entity<GroupMember>()
                .HasRequired(gm => gm.Group)
                .WithMany(g => g.Members)
                .HasForeignKey(gm => gm.GroupId)
                .WillCascadeOnDelete(true); // 群聊删除时，成员关系也删除

            // 与 ApplicationUser 的关系
            modelBuilder.Entity<GroupMember>()
                .HasRequired(gm => gm.User)
                .WithMany(u => u.GroupMemberships)
                .HasForeignKey(gm => gm.UserId)
                .WillCascadeOnDelete(false); // 禁用级联删除
        }

        // 配置 ChatGroup 实体
        private void ConfigureChatGroup(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChatGroup>()
                .HasKey(g => g.Id);
        }
        private void ConfigureAlumniJobPosting(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AlumniJobPosting>().ToTable("AlumniJobPostings");

            modelBuilder.Entity<AlumniJobPosting>()
                .HasKey(p => p.Id);

            // 一对多关系：ApplicationUser (1) <-> AlumniJobPosting (many)
            modelBuilder.Entity<AlumniJobPosting>()
                .HasRequired(p => p.Alumni)
                .WithMany(u => u.JobPostings)
                .HasForeignKey(p => p.AlumniId)
                .WillCascadeOnDelete(false); // 根据业务决定是否 true/false
        }
    }
}