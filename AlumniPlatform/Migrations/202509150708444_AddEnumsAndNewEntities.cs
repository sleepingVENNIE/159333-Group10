namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddEnumsAndNewEntities : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.GroupMembers", "Role", c => c.Int(nullable: false));
            AddColumn("dbo.ChatGroups", "OwnerId", c => c.String(maxLength: 128));
            CreateIndex("dbo.ChatGroups", "OwnerId");
            AddForeignKey("dbo.ChatGroups", "OwnerId", "dbo.AspNetUsers", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ChatGroups", "OwnerId", "dbo.AspNetUsers");
            DropIndex("dbo.ChatGroups", new[] { "OwnerId" });
            DropColumn("dbo.ChatGroups", "OwnerId");
            DropColumn("dbo.GroupMembers", "Role");
        }
    }
}
