using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;

namespace AlumniPlatform
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // 必须启用特性路由（优先于传统路由）
            config.MapHttpAttributeRoutes();

            // 传统路由（可选，不影响特性路由）
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
        }
    }
}