using AlumniPlatform.Models;
using AlumniPlatform.Models.user;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace AlumniPlatform.Controllers
{
    public class AlumniController : Controller
    {
        private AlumniNetworkingPlatformContext db = new AlumniNetworkingPlatformContext();
        private ApplicationUserManager _userManager;

        public AlumniController()
        {
        }

        public AlumniController(ApplicationUserManager userManager)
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
        //// GET: Alumni
        //public ActionResult Index()
        //{
        //    //// 获取所有校友并按毕业年份降序排列
        //    //var alumniList = db.Alumni
        //    //    .OrderByDescending(a => a.GraduationYear)
        //    //    .ToList();

        //    //return View(alumniList);
        //}

        // GET: Alumni/Details/5
        public ActionResult Details(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Alumni alumni = db.Alumni.Find(id);

            if (alumni == null)
            {
                return HttpNotFound();
            }

            return View(@alumni);
        }

        public ActionResult Index(string searchString, string industryFilter, int? graduationYear, string skillFilter, string locationFilter, string mentorFilter)
        {
            // 获取所有校友
            var alumni = from a in db.Alumni select a;

            // 应用搜索条件 - 修复空值检查
            if (!String.IsNullOrEmpty(searchString))
            {
                alumni = alumni.Where(a =>
                    (a.Name != null && a.Name.Contains(searchString)) ||
                    (a.CurrentCompany != null && a.CurrentCompany.Contains(searchString)) ||
                    (a.Skills != null && a.Skills.Contains(searchString)));
            }

            // 修复技能筛选 - 处理空值
            if (!String.IsNullOrEmpty(skillFilter))
            {
                alumni = alumni.Where(a => a.Skills != null && a.Skills.Contains(skillFilter));
            }

            // 修复地点筛选 - 处理空值
            if (!String.IsNullOrEmpty(locationFilter))
            {
                alumni = alumni.Where(a => a.Location != null && a.Location.Contains(locationFilter));
            }

            // 修复行业筛选 - 处理空值
            if (!String.IsNullOrEmpty(industryFilter))
            {
                alumni = alumni.Where(a => a.Industry != null && a.Industry == industryFilter);
            }

            // 修复毕业年份筛选
            if (graduationYear.HasValue && graduationYear.Value > 0)
            {
                alumni = alumni.Where(a => a.GraduationYear == graduationYear.Value);
            }

            // 修复导师筛选逻辑 - 添加空值检查
            if (!string.IsNullOrEmpty(mentorFilter))
            {
                bool isMentor = mentorFilter.ToLower() == "true";
                alumni = alumni.Where(a => a.IsMentor == isMentor);
            }

            // 获取行业列表用于下拉框 - 修复空值问题
            ViewBag.IndustryList = new SelectList(
                db.Alumni
                    .Where(a => !string.IsNullOrEmpty(a.Industry))
                    .Select(a => a.Industry)
                    .Distinct()
                    .OrderBy(i => i)
                    .ToList()
            );

            // 获取毕业年份列表用于下拉框 - 修复空值问题
            ViewBag.GraduationYears = new SelectList(
                db.Alumni
                    .Where(a => a.GraduationYear.HasValue)
                    .Select(a => a.GraduationYear.Value)
                    .Distinct()
                    .OrderByDescending(y => y)
                    .ToList()
            );

            // 获取专业技能列表用于下拉框 - 修复空值和分割技能
            var allSkills = db.Alumni
                .Where(a => !string.IsNullOrEmpty(a.Skills))
                .Select(a => a.Skills)
                .ToList();

            // 分割技能字符串并去重
            var skillList = new List<string>();
            foreach (var skills in allSkills)
            {
                if (!string.IsNullOrEmpty(skills))
                {
                    // 假设技能用逗号分隔
                    var splitSkills = skills.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    skillList.AddRange(splitSkills.Select(s => s.Trim()));
                }
            }

            ViewBag.SkillList = new SelectList(
                skillList.Distinct().OrderBy(s => s).ToList()
            );

            // 获取地点列表用于下拉框 - 修复空值问题
            ViewBag.LocationList = new SelectList(
                db.Alumni
                    .Where(a => !string.IsNullOrEmpty(a.Location))
                    .Select(a => a.Location)
                    .Distinct()
                    .OrderBy(l => l)
                    .ToList()
            );

            // 保存当前筛选条件以便在视图中显示
            ViewBag.CurrentSearch = searchString;
            ViewBag.CurrentSkillFilter = skillFilter;
            ViewBag.CurrentLocationFilter = locationFilter;
            ViewBag.CurrentMentorFilter = mentorFilter;
            ViewBag.CurrentIndustryFilter = industryFilter;
            ViewBag.CurrentGraduationYear = graduationYear;

            // 添加结果计数
            ViewBag.ResultCount = alumni.Count();

            return View(alumni.OrderByDescending(a => a.GraduationYear).ToList());
        }

        // GET: Alumni/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // 首先尝试查找现有的校友记录
            Alumni alumni = db.Alumni.Find(id);

            if (alumni == null)
            {
                // 如果找不到记录，创建一个新的Alumni对象并预填充基本信息
                alumni = new Alumni { Id = id };

                // 从UserManager获取用户基本信息
                var user = UserManager.FindByIdAsync(id).Result;
                if (user != null)
                {
                    alumni.UserName = user.UserName;
                    alumni.Email = user.Email;
                    alumni.Name = user.Name;
                }
            }

            ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", alumni.UniversitycampusID);
            return View(alumni);
        }

        // POST: Alumni/Edit/5 - 保存完善的信息
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Alumni alumni, HttpPostedFileBase avatar)
        {
            if (ModelState.IsValid)
            {
                // 处理头像上传
                if (avatar != null && avatar.ContentLength > 0)
                {
                    try
                    {
                        string uploadsDir = Server.MapPath("~/Uploads/Alumni");
                        if (!Directory.Exists(uploadsDir))
                        {
                            Directory.CreateDirectory(uploadsDir);
                        }

                        // 删除旧的头像文件（如果存在）
                        if (!string.IsNullOrEmpty(alumni.ProfilePictureUrl))
                        {
                            string oldFilePath = Server.MapPath(alumni.ProfilePictureUrl);
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatar.FileName);
                        string filePath = Path.Combine(uploadsDir, fileName);
                        avatar.SaveAs(filePath);
                        alumni.ProfilePictureUrl = "~/Uploads/Alumni/" + fileName;
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "文件上传失败: " + ex.Message);
                        ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", alumni.UniversitycampusID);
                        return View(alumni);
                    }
                }

                // 检查记录是否已存在
                var existingAlumni = db.Alumni.Find(alumni.Id);
                if (existingAlumni != null)
                {
                    // 更新现有记录
                    db.Entry(existingAlumni).CurrentValues.SetValues(alumni);
                    db.Entry(existingAlumni).State = EntityState.Modified;
                }
                else
                {
                    // 添加新记录
                    db.Alumni.Add(alumni);
                }

                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", alumni.UniversitycampusID);
            return View(alumni);
        }

        public ActionResult Delete(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Alumni alumni = db.Alumni.Find(id);
            if (alumni == null)
            {
                return HttpNotFound();
            }
            return View(@alumni);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            Alumni alumni = db.Alumni.Find(id);
            if (alumni == null)
            {
                return HttpNotFound();
            }

            db.Alumni.Remove(alumni);

            try
            {
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                // 处理可能的异常
                ModelState.AddModelError("", "Delete failed:" + ex.Message);
                return View("Delete", alumni);
            }

            return RedirectToAction("Index");
        }

        //create
        public ActionResult Create(string userId)
        {
            // 使用一致的ViewBag名称
            ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name");

            Alumni alumni = new Alumni();
            if (!string.IsNullOrEmpty(userId))
            {
                var user = UserManager.FindByIdAsync(userId).Result;
                if (user != null)
                {
                    alumni.Id = userId;
                    alumni.UserName = user.UserName;
                    alumni.Email = user.Email;
                }
            }

            return View(alumni);
        }

        // 修改 Create 方法 - POST（完善信息，不是创建账户）
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,Name,Email,UserName,GraduationYear,Degree,CurrentCompany,CurrentPosition,Industry,Skills,IsMentor,CareerHistory,UniversitycampusID")] Alumni alumni, HttpPostedFileBase avatar)
        {
            if (ModelState.IsValid)
            {
                if (avatar != null && avatar.ContentLength > 0)
                {
                    // var fileName = Path.GetFileName(avatar.FileName);
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatar.FileName);
                    var path = Path.Combine(Server.MapPath("~/Uploads/Alumni"), fileName);
                    avatar.SaveAs(path);
                    alumni.ProfilePictureUrl = "~/Uploads/Alumni/" + fileName;
                }

                // 直接添加到校友集合（用户已在AccountController中创建）
                db.Alumni.Add(alumni);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", alumni.UniversitycampusID);
            return View(alumni);
        }

        public ActionResult Spotlight()
        {
            // 获取所有有Bio的校友
            var alumniWithBio = db.Alumni
                .Where(a => a != null && !string.IsNullOrEmpty(a.Bio))
                .OrderByDescending(a => a.GraduationYear)
                .ToList();

            return View(alumniWithBio);
        }
        public ActionResult Only(string searchString, string industryFilter, int? graduationYear)
        {
            // 获取所有校友
            var alumni = from a in db.Alumni select a;

            // 应用搜索条件
            if (!String.IsNullOrEmpty(searchString))
            {
                alumni = alumni.Where(a =>
                    a.Name.Contains(searchString) ||
                    a.CurrentCompany.Contains(searchString) ||
                    a.Skills.Contains(searchString));
            }

            if (!String.IsNullOrEmpty(industryFilter))
            {
                alumni = alumni.Where(a => a.Industry == industryFilter);
            }

            if (graduationYear.HasValue)
            {
                alumni = alumni.Where(a => a.GraduationYear == graduationYear.Value);
            }

            // 获取行业列表用于下拉框
            ViewBag.IndustryList = new SelectList(
                db.Alumni.Select(a => a.Industry).Distinct().ToList()
            );

            // 获取毕业年份列表用于下拉框
            ViewBag.GraduationYears = new SelectList(
                db.Alumni.Select(a => a.GraduationYear).Distinct().OrderByDescending(y => y).ToList()
            );

            return View(alumni.OrderByDescending(a => a.GraduationYear).ToList());
        }
    }
}