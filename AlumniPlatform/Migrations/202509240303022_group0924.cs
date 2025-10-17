namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class group0924 : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Messages", "IsGroupInvite", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Messages", "IsGroupInvite");
        }
    }
}
