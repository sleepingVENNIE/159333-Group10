namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class MigrationName1 : DbMigration
    {
        public override void Up()
        {
            DropForeignKey("dbo.Messages", "GroupId", "dbo.ChatGroups");
            DropIndex("dbo.GroupMembers", new[] { "UserId" });
            DropIndex("dbo.Messages", new[] { "SenderId" });
            DropIndex("dbo.Messages", new[] { "ReceiverId" });
            DropIndex("dbo.Messages", new[] { "GroupId" });
            AlterColumn("dbo.GroupMembers", "UserId", c => c.String(nullable: false, maxLength: 128));
            AlterColumn("dbo.Messages", "SenderId", c => c.String(nullable: false, maxLength: 128));
            CreateIndex("dbo.GroupMembers", "UserId");
            CreateIndex("dbo.Messages", new[] { "SenderId", "ReceiverId" }, name: "IX_Message_SenderReceiver");
            CreateIndex("dbo.Messages", new[] { "GroupId", "SentAt" }, name: "IX_Message_Group");
            AddForeignKey("dbo.Messages", "GroupId", "dbo.ChatGroups", "Id", cascadeDelete: true);
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Messages", "GroupId", "dbo.ChatGroups");
            DropIndex("dbo.Messages", "IX_Message_Group");
            DropIndex("dbo.Messages", "IX_Message_SenderReceiver");
            DropIndex("dbo.GroupMembers", new[] { "UserId" });
            AlterColumn("dbo.Messages", "SenderId", c => c.String(maxLength: 128));
            AlterColumn("dbo.GroupMembers", "UserId", c => c.String(maxLength: 128));
            CreateIndex("dbo.Messages", "GroupId");
            CreateIndex("dbo.Messages", "ReceiverId");
            CreateIndex("dbo.Messages", "SenderId");
            CreateIndex("dbo.GroupMembers", "UserId");
            AddForeignKey("dbo.Messages", "GroupId", "dbo.ChatGroups", "Id");
        }
    }
}
