namespace AlumniPlatform.Migrations
{
    using AlumniPlatform.Models;
    using AlumniPlatform.Models.user;
    using System;
    using System.Collections.Generic;
    using System.Data.Entity;
    using System.Data.Entity.Migrations;
    using System.Linq;
    using Microsoft.AspNet.Identity;
    internal sealed class Configuration : DbMigrationsConfiguration<AlumniPlatform.Models.AlumniNetworkingPlatformContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = true;
           // ContextKey = "AlumniPlatform.Models.AlumniNetworkingPlatformContext";
        }

        protected override void Seed(AlumniPlatform.Models.AlumniNetworkingPlatformContext context)
        {
        
        }

    
    }
}
