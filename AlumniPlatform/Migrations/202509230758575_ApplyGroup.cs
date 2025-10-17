namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class ApplyGroup : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Messages", "IsGroupApply", c => c.Boolean(nullable: false));
            AddColumn("dbo.Messages", "UserId", c => c.String(maxLength: 128));
            CreateIndex("dbo.Messages", "UserId");
            AddForeignKey("dbo.Messages", "UserId", "dbo.AspNetUsers", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Messages", "UserId", "dbo.AspNetUsers");
            DropIndex("dbo.Messages", new[] { "UserId" });
            DropColumn("dbo.Messages", "UserId");
            DropColumn("dbo.Messages", "IsGroupApply");
        }
    }
}
