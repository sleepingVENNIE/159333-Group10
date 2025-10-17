namespace AlumniPlatform.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class ApplyGroup1 : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Messages", "IsHandled", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Messages", "IsHandled");
        }
    }
}
