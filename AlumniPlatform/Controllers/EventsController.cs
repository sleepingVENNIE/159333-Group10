using AlumniPlatform.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using AlumniPlatform.Models.user;

namespace AlumniPlatform.Controllers
{
    public class EventsController : Controller
    {
        private ApplicationUserManager _userManager;
        private AlumniNetworkingPlatformContext db = new AlumniNetworkingPlatformContext();
        public EventsController()
        {
        }
        public EventsController(ApplicationUserManager userManager)
        {
            UserManager = userManager;
            //SignInManager = signInManager;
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
        // GET: Events
        public ActionResult Index()
        {
            var list = db.Events.ToList();
            var userId = User.Identity.GetUserId();

            // 更准确的管理员检查方法
            var user = db.Users.Find(userId);
            bool isAdmin = user is Admin;
            ViewBag.IsAdmin = isAdmin;
            return View(list);
        }

        // GET: Events/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Event @event = db.Events.Find(id);
            if (@event == null)
            {
                return HttpNotFound();
            }
            var userId = User.Identity.GetUserId();

            // 更准确的管理员检查方法
            var user = db.Users.Find(userId);
            bool isAdmin = user is Admin;
            ViewBag.IsAdmin = isAdmin;
            return View(@event);
        }

        // GET: Events/Create
        [Authorize]
        public ActionResult Create()
        {
            return View();
        }



        // GET: Events/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Event @event = db.Events.Find(id);
            if (@event == null)
            {
                return HttpNotFound();
            }
            return View(@event);
        }

        // POST: Events/Edit/5
        // 为了防止“过多发布”攻击，请启用要绑定到的特定属性；有关
        // 更多详细信息，请参阅 https://go.microsoft.com/fwlink/?LinkId=317598。
        [HttpPost]
        [ValidateAntiForgeryToken]
        // POST: Events/Edit/5
        public ActionResult Edit(Event @event, HttpPostedFileBase imageFile)
        {
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                var fileName = Path.GetFileName(imageFile.FileName);
              
                string extension = Path.GetExtension(fileName);
                string newName = Guid.NewGuid().ToString() + extension; // 生成唯一英文名
                var path = Path.Combine(Server.MapPath("~/Uploads/Event/"), newName);
                imageFile.SaveAs(path);
                @event.ImagePath = "~/Uploads/Event/" + newName;
            }

            if (ModelState.IsValid)
            {
                db.Entry(@event).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(@event);
        }


        // GET: Events/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Event @event = db.Events.Find(id);
            if (@event == null)
            {
                return HttpNotFound();
            }
            return View(@event);
        }

        // POST: Events/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Event @event = db.Events.Find(id);
            db.Events.Remove(@event);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
        // POST: Events/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Event @event, HttpPostedFileBase imageFile)
        {
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                var fileName = Path.GetFileName(imageFile.FileName);
                var dire = Server.MapPath("~/Uploads/Event/");
                if (!Directory.Exists(dire))
                {
                    Directory.CreateDirectory(dire);
                }
                string extension = Path.GetExtension(fileName);
                string newName = Guid.NewGuid().ToString() + extension;
                var path = Path.Combine(dire, newName);
                imageFile.SaveAs(path);
                @event.ImagePath = "~/Uploads/Event/" + newName; // 保存相对路径
            }

            if (ModelState.IsValid)
            {
                db.Events.Add(@event);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(@event);
        }

        [Authorize]
        // GET: Events/Register/5
        public ActionResult Register(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // 验证事件是否存在，不需要其他逻辑
            Event @event = db.Events.Find(id);
            if (@event == null)
            {
                return HttpNotFound();
            }
            var registrationModel = new EventRegistrationViewModel
            {
                EventId = @event.Id,
                Title=@event.Title,
            };
            // 若用户已登录，预填姓名和邮箱
           
            var userid = User.Identity.GetUserId();
            if (!string.IsNullOrEmpty(userid))
            {
                var user = UserManager.FindById(userid);
                registrationModel.Name = user.Name;
                registrationModel.Email = user.Email;
            }
           
            return View(registrationModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken] // 验证防伪令牌，防止CSRF攻击
        public ActionResult Register(EventRegistrationViewModel model)
        {
            // 1. 模型验证（检查必填项、邮箱格式等）
            if (!ModelState.IsValid)
            {
                return View(model); // 验证失败，返回页面显示错误
            }

            // 2. 检查活动是否存在且未结束
            var eventModel = db.Events.Find(model.EventId);
            if (eventModel == null)
            {
                ModelState.AddModelError("", "The activity does not exist or has ended.");
                return HttpNotFound();
            }
            if (eventModel.Registrations.Count>=eventModel.Quota)
            {
                ModelState.AddModelError("", "The quota is full.");
                return View(model);
            }
            var user = UserManager.FindByEmail(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "This email has not been registered with an account. Please register an account first.");
                return View(model);
            }
            // 3. 检查是否已报名（避免重复报名）
            var isAlreadyRegistered = db.EventRegistrations.Any(
                ea => ea.EventId == model.EventId && ea.UserId == user.Id);
            if (isAlreadyRegistered)
            {
                ModelState.AddModelError("", "You have already registered for the event.");
                return View(model);
            }

            // 4. 保存报名记录到数据库
            var attendance = new EventRegistration
            {
                EventId = model.EventId,
                UserId = user.Id,
                RegistrationTime = DateTime.Now
            };
            db.EventRegistrations.Add(attendance);
            db.SaveChanges();

            // 5. 报名成功，重定向到活动详情页或成功提示页
            ModelState.AddModelError("", "Successfully registered！");
            return View(model);
            //TempData["SuccessMessage"] = "Registration successful！";
            //return RedirectToAction("Details", "Events", new { id = model.EventId });
        }
    }

}
