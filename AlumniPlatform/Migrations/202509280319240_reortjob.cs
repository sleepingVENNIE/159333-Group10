namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class reortjob : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Reports", "JobId", c => c.Int());
            CreateIndex("dbo.Reports", "JobId");
            AddForeignKey("dbo.Reports", "JobId", "dbo.AlumniJobPostings", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Reports", "JobId", "dbo.AlumniJobPostings");
            DropIndex("dbo.Reports", new[] { "JobId" });
            DropColumn("dbo.Reports", "JobId");
        }
    }
}
