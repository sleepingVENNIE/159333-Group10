namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAlumniJobPosting : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AlumniJobPostings",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        AlumniId = c.String(nullable: false, maxLength: 128),
                        Position = c.String(nullable: false, maxLength: 200),
                        CompanyName = c.String(nullable: false, maxLength: 200),
                        Industry = c.String(maxLength: 200),
                        Title = c.String(nullable: false, maxLength: 200),
                        Type = c.String(maxLength: 100),
                        JobDescription = c.String(nullable: false, maxLength: 4000),
                        Salary = c.String(maxLength: 100),
                        PostedDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AspNetUsers", t => t.AlumniId)
                .Index(t => t.AlumniId);
            
            CreateTable(
                "dbo.Reports",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ReporterId = c.String(nullable: false, maxLength: 128),
                        ReportedUserId = c.String(maxLength: 128),
                        EventId = c.Int(),
                        Reason = c.String(nullable: false),
                        IsReviewed = c.Boolean(nullable: false),
                        ReportedDate = c.DateTime(nullable: false),
                        ApplicationUser_Id = c.String(maxLength: 128),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Events", t => t.EventId)
                .ForeignKey("dbo.AspNetUsers", t => t.ReportedUserId)
                .ForeignKey("dbo.AspNetUsers", t => t.ReporterId, cascadeDelete: true)
                .ForeignKey("dbo.AspNetUsers", t => t.ApplicationUser_Id)
                .Index(t => t.ReporterId)
                .Index(t => t.ReportedUserId)
                .Index(t => t.EventId)
                .Index(t => t.ApplicationUser_Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Reports", "ApplicationUser_Id", "dbo.AspNetUsers");
            DropForeignKey("dbo.Reports", "ReporterId", "dbo.AspNetUsers");
            DropForeignKey("dbo.Reports", "ReportedUserId", "dbo.AspNetUsers");
            DropForeignKey("dbo.Reports", "EventId", "dbo.Events");
            DropForeignKey("dbo.AlumniJobPostings", "AlumniId", "dbo.AspNetUsers");
            DropIndex("dbo.Reports", new[] { "ApplicationUser_Id" });
            DropIndex("dbo.Reports", new[] { "EventId" });
            DropIndex("dbo.Reports", new[] { "ReportedUserId" });
            DropIndex("dbo.Reports", new[] { "ReporterId" });
            DropIndex("dbo.AlumniJobPostings", new[] { "AlumniId" });
            DropTable("dbo.Reports");
            DropTable("dbo.AlumniJobPostings");
        }
    }
}
