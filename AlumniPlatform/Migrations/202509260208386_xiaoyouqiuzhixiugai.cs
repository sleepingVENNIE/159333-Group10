namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class xiaoyouqiuzhixiugai : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.JobApplications",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        AlumniJobPostingId = c.Int(nullable: false),
                        StudentId = c.String(nullable: false, maxLength: 128),
                        ApplicationContent = c.String(nullable: false, maxLength: 4000),
                        ResumePath = c.String(nullable: false, maxLength: 255),
                        ApplicationDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AlumniJobPostings", t => t.AlumniJobPostingId, cascadeDelete: true)
                .ForeignKey("dbo.AspNetUsers", t => t.StudentId, cascadeDelete: true)
                .Index(t => t.AlumniJobPostingId)
                .Index(t => t.StudentId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.JobApplications", "StudentId", "dbo.AspNetUsers");
            DropForeignKey("dbo.JobApplications", "AlumniJobPostingId", "dbo.AlumniJobPostings");
            DropIndex("dbo.JobApplications", new[] { "StudentId" });
            DropIndex("dbo.JobApplications", new[] { "AlumniJobPostingId" });
            DropTable("dbo.JobApplications");
        }
    }
}
