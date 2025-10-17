using AlumniPlatform.Models;
using AlumniPlatform.Models.user;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using System;
using System.Collections.Generic;
using System.Data.Entity; // 添加这一行
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace AlumniPlatform.Controllers
{
    public class ReportsController : Controller
    {
        private ApplicationUserManager _userManager;
        private AlumniNetworkingPlatformContext db = new AlumniNetworkingPlatformContext();
        public ReportsController()
        {
        }
        public ReportsController(ApplicationUserManager userManager)
        {
            UserManager = userManager;

        }

        public ApplicationUserManager UserManager
        {
            get
            {
                return _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            }
            private set
            {
                _userManager = value;
            }
        }

        // GET: Reports
        // 在 ReportsController.cs 中修改 Index 方法
        public ActionResult Index()
        {
            var userId = User.Identity.GetUserId();

            // 更准确的管理员检查方法
            var user = db.Users.Find(userId);
            bool isAdmin = user is Admin; // 使用类型检查而不是 GetRole() 方法

            IQueryable<Report> reportsQuery = db.Reports;

            // 如果不是管理员，只显示自己的举报
            if (!isAdmin)
            {
                reportsQuery = reportsQuery.Where(r => r.ReporterId == userId);
            }

            // 包含相关的导航属性
            var reports = reportsQuery
                .Include(r => r.Reporter)
                .Include(r => r.ReportedUser)
                .Include(r => r.Event)
                .Include(r => r.Job)
                .OrderByDescending(r => r.ReportedDate)
                .ToList();

            // 传递管理员状态到视图
            ViewBag.IsAdmin = isAdmin;

            return View(reports);
        }

        // GET: Reports/Details/5
        public ActionResult Details(int id)
        {
            var detail = db.Reports
                .Include(r => r.Reporter)
                .Include(r => r.ReportedUser)
                .Include(r => r.Event)
                .Include(r => r.Job)
                .FirstOrDefault(a => a.Id == id);
            return View(detail);
        }

        // GET: Reports/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Reports/Create
        [HttpPost]
        public ActionResult Create(FormCollection collection)
        {
            try
            {
                var dto = db.Reports.Create();
                var targetType = collection.Get("targetType");
                var targetId = collection.Get("targetId");
                var details = collection.Get("details");
                switch (targetType)
                {
                    case "user":
                        var user = db.Users.FirstOrDefault(a => a.Id == targetId || a.Name == targetId || a.UserName == targetId || a.Email == targetId);
                        if (user != null)
                        {
                            dto.ReportedUserId = user.Id;
                        }
                        else
                        {
                            ViewBag.Error = "未找到指定的用户，请检查输入的用户名、ID或邮箱";
                            return View();
                        }
                        break;
                    case "post":
                        var events = db.Events.FirstOrDefault(a => a.Id.ToString() == targetId || a.Title == targetId);
                        if (events != null)
                        {
                            dto.EventId = events.Id;
                        }
                        else
                        {
                            ViewBag.Error = "未找到指定的活动，请检查输入的活动标题或ID";
                            return View();
                        }
                        break;
                    case "comment":
                        var job = db.AlumniJobPostings.FirstOrDefault(a => a.Id.ToString() == targetId || a.CompanyName == targetId || a.Title == targetId || a.JobDescription == targetId || a.Position == targetId);
                        if (job != null)
                        {
                            dto.JobId = job.Id; // 只设置JobId，不要设置Job对象
                        }
                        else
                        {
                            ViewBag.Error = "未找到指定的职位，请检查输入的公司名称、职位标题或ID";
                            return View();
                        }
                        break;
                    case "message":
                        ViewBag.Error = "消息举报功能暂未实现";
                        return View();
                    default:
                        ViewBag.Error = "请选择有效的举报类型";
                        return View();
                }

                dto.ReporterId = User.Identity.GetUserId();
                dto.Reason = details;
                dto.ReportedDate = DateTime.Now;
                db.Reports.Add(dto);
                db.SaveChanges();
                return RedirectToAction("Index");

            }
            catch (Exception ex)
            {
                ViewBag.Error = "提交举报时发生错误：" + ex.Message;
                return View();
            }
        }

        // GET: Reports/Edit/5
        public ActionResult Edit(int id)
        {
            var userId = User.Identity.GetUserId();

            // 更准确的管理员检查方法
            var user = db.Users.Find(userId);
            bool isAdmin = user is Admin;
            ViewBag.IsAdmin = isAdmin;
            var report = db.Reports.FirstOrDefault(a => a.Id == id);
            return View(report);
        }

        // POST: Reports/Edit/5
        [HttpPost]
        public ActionResult Edit(Report dto)
        {
            try
            {
                var report = db.Reports.FirstOrDefault(a => a.Id == dto.Id);
                // TODO: Add update logic here
                report.IsReviewed = dto.IsReviewed;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            catch
            {
                return View();
            }
        }

        // GET: Reports/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: Reports/Delete/5
        [HttpPost]
        public ActionResult Delete(int id, FormCollection collection)
        {
            try
            {
                // TODO: Add delete logic here

                return RedirectToAction("Index");
            }
            catch
            {
                return View();
            }
        }
    }
}