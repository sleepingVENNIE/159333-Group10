using AlumniPlatform.Models;
using AlumniPlatform.Models.user;
using Microsoft.AspNet.Identity;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace AlumniPlatform.Controllers
{
    public class AlumniJobPostingsController : Controller
    {
        private AlumniNetworkingPlatformContext db = new AlumniNetworkingPlatformContext();

        public ActionResult Index(string industryFilter, string typeFilter, string salaryFilter, int? daysFilter)
        {
            var alumniJobPostings = db.AlumniJobPostings.Include(a => a.Alumni).AsQueryable();

            // 1. 应用行业筛选
            if (!string.IsNullOrEmpty(industryFilter) && industryFilter != "All")
            {
                alumniJobPostings = alumniJobPostings.Where(j => j.Industry.Contains(industryFilter));
            }

            // 2. 应用工作类型筛选
            if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "All")
            {
                alumniJobPostings = alumniJobPostings.Where(j => j.Type.Contains(typeFilter));
            }
            // 4. 应用发布时间筛选
            if (daysFilter.HasValue)
            {
                DateTime filterDate = DateTime.Now.AddDays(-daysFilter.Value);
                alumniJobPostings = alumniJobPostings.Where(j => j.PostedDate >= filterDate);
            }

            // 获取所有不重复的行业列表
            var industryList = db.AlumniJobPostings
                .Select(j => j.Industry)
                .Distinct()
                .Where(s => s != null)
                .OrderBy(s => s)
                .ToList();

            // 获取所有不重复的工作类型列表
            var typeList = db.AlumniJobPostings
                .Select(j => j.Type)
                .Distinct()
                .Where(s => s != null)
                .OrderBy(s => s)
                .ToList();

            // 使用 SelectList
            ViewBag.Industries = new SelectList(industryList, industryFilter);
            ViewBag.JobTypes = new SelectList(typeList, typeFilter);

            // 传递其他筛选参数
            ViewBag.IndustryFilter = industryFilter;
            ViewBag.TypeFilter = typeFilter;
            ViewBag.SalaryFilter = salaryFilter;
            ViewBag.DaysFilter = daysFilter;
            var userId = User.Identity.GetUserId();

            // 更准确的管理员检查方法
            var user = db.Users.Find(userId);
            bool isAdmin = user is Admin;
            ViewBag.IsAdmin = isAdmin;
            ViewBag.IsStudent = user is Student;
            return View(alumniJobPostings.OrderByDescending(j => j.PostedDate).ToList());
        }
        // 获取校友信息的AJAX方法
        public ActionResult GetAlumniInfo(string id)
        {
            try
            {
                var alumni = db.Users.Find(id);
                if (alumni == null)
                {
                    return Json(new { success = false, message = "Alumni not found" }, JsonRequestBehavior.AllowGet);
                }

                var alumniInfo = new
                {
                    name = alumni.Name,
                    email = alumni.Email,
                    phone = alumni.PhoneNumber,

                    avatar = !string.IsNullOrEmpty(alumni.ProfilePictureUrl)
                            ? Url.Content(alumni.ProfilePictureUrl)
                            : Url.Content("~/Images/default-cover.jpg")
                };

                return Json(new { success = true, alumni = alumniInfo }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }


        // GET: AlumniJobPostings/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AlumniJobPosting alumniJobPosting = db.AlumniJobPostings.Find(id);
            if (alumniJobPosting == null)
            {
                return HttpNotFound();
            }
            return View(alumniJobPosting);
        }

        // GET: AlumniJobPostings/Create
        [Authorize]
        public ActionResult Create()
        {
            var model = new AlumniJobPosting
            {
                AlumniId = User.Identity.GetUserId(),
                PostedDate = DateTime.Now
            };
            return View(model);
        }


        // POST: AlumniJobPostings/Create
        // 为了防止“过多发布”攻击，请启用要绑定到的特定属性；有关
        // 更多详细信息，请参阅 https://go.microsoft.com/fwlink/?LinkId=317598。
        // POST: AlumniJobPostings/Create
        // 启用要绑定到的特定属性，有关 详细信息，请参阅 https://go.microsoft.com/fwlink/?LinkId=317598。
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Position,CompanyName,Industry,Title,Type,JobDescription,Salary")] AlumniJobPosting alumniJobPosting)
        {
            // 1. 设置模型中必填但未在表单中提交的字段
            // 获取当前登录用户的 ID 并赋值给 AlumniId
            alumniJobPosting.AlumniId = User.Identity.GetUserId();
            // 设置发布日期为当前时间
            alumniJobPosting.PostedDate = DateTime.Now;

            // 2. 清除因以上两个字段缺失（未提交）而导致的验证错误
            ModelState.Remove("AlumniId");
            ModelState.Remove("PostedDate");

            // 3. 重新检查模型状态（现在应只对表单提交的字段进行验证）
            if (ModelState.IsValid)
            {
                // 验证通过，执行保存和重定向
                db.AlumniJobPostings.Add(alumniJobPosting);
                db.SaveChanges();
                return RedirectToAction("Index"); // 成功重定向到 Index 页面
            }

            // 验证失败（表单中的其他必填字段仍有问题），返回当前视图并显示错误信息
            // Re-select the dropdown data if needed (although AlumniId is now set)
            ViewBag.AlumniId = new SelectList(db.Users, "Id", "Name", alumniJobPosting.AlumniId);
            return View(alumniJobPosting);
        }

        // GET: AlumniJobPostings/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AlumniJobPosting alumniJobPosting = db.AlumniJobPostings.Find(id);
            if (alumniJobPosting == null)
            {
                return HttpNotFound();
            }
            ViewBag.AlumniId = new SelectList(db.Users, "Id", "Name", alumniJobPosting.AlumniId);
            return View(alumniJobPosting);
        }

        // POST: AlumniJobPostings/Edit/5
        // 为了防止“过多发布”攻击，请启用要绑定到的特定属性；有关
        // 更多详细信息，请参阅 https://go.microsoft.com/fwlink/?LinkId=317598。
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,AlumniId,Position,CompanyName,Industry,Title,Type,JobDescription,Salary,PostedDate")] AlumniJobPosting alumniJobPosting)
        {
            if (ModelState.IsValid)
            {
                db.Entry(alumniJobPosting).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.AlumniId = new SelectList(db.Users, "Id", "Name", alumniJobPosting.AlumniId);
            return View(alumniJobPosting);
        }

        // GET: AlumniJobPostings/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AlumniJobPosting alumniJobPosting = db.AlumniJobPostings.Find(id);
            if (alumniJobPosting == null)
            {
                return HttpNotFound();
            }
            return View(alumniJobPosting);
        }

        // POST: AlumniJobPostings/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            AlumniJobPosting alumniJobPosting = db.AlumniJobPostings.Find(id);
            db.AlumniJobPostings.Remove(alumniJobPosting);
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

        // GET: AlumniJobPostings/Apply/5
        public ActionResult Apply(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AlumniJobPosting jobPosting = db.AlumniJobPostings.Find(id);
            if (jobPosting == null)
            {
                return HttpNotFound();
            }
            // 传递职位信息到视图
            ViewBag.JobPosting = jobPosting;
            return View();
        }

        // POST: AlumniJobPostings/Apply/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Apply(int id, string applicationContent, HttpPostedFileBase resumeFile)
        {
            if (resumeFile == null || resumeFile.ContentLength == 0)
            {
                ModelState.AddModelError("resumeFile", "Please upload your resume.");
                // 如果有错误，重新加载视图并传递职位信息
                ViewBag.JobPosting = db.AlumniJobPostings.Find(id);
                return View();
            }

            // 检查文件格式和大小
            var supportedTypes = new[] { "pdf", "doc", "docx" };
            var fileExt = System.IO.Path.GetExtension(resumeFile.FileName).Substring(1).ToLower();
            if (!supportedTypes.Contains(fileExt) || resumeFile.ContentLength > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("resumeFile", "Supported formats: PDF, DOC, DOCX (Max 5MB)");
                ViewBag.JobPosting = db.AlumniJobPostings.Find(id);
                return View();
            }

            try
            {
                // 保存文件
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(resumeFile.FileName);
                string path = Path.Combine(Server.MapPath("~/App_Data/Resumes"), fileName);
                resumeFile.SaveAs(path);

                var application = new JobApplication
                {
                    AlumniJobPostingId = id,
                    StudentId = User.Identity.GetUserId(),
                    ApplicationContent = applicationContent,
                    ResumePath = fileName, // 存储文件名，以便后续下载
                    ApplicationDate = DateTime.Now
                };

                db.JobApplications.Add(application);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Your application has been submitted successfully!";
                return RedirectToAction("Index"); // 提交成功后重定向
            }
            catch (Exception ex)
            {
                // 记录错误
                ModelState.AddModelError("", "An error occurred while submitting your application: " + ex.Message);
                ViewBag.JobPosting = db.AlumniJobPostings.Find(id);
                return View();
            }
        }

        // GET: AlumniJobPostings/Applications/5
        public ActionResult Applications(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var jobPosting = db.AlumniJobPostings.Include(j => j.Alumni).Include(j => j.Applications).FirstOrDefault(j => j.Id == id);
            if (jobPosting == null)
            {
                return HttpNotFound();
            }

            // 验证当前用户是否是该职位的发布者
            if (jobPosting.AlumniId != User.Identity.GetUserId())
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }

            // 加载相关的学生信息
            foreach (var app in jobPosting.Applications)
            {
                db.Entry(app).Reference(a => a.Student).Load();
            }

            return View(jobPosting);
        }

        // GET: AlumniJobPostings/DownloadResume/fileName
        public FileResult DownloadResume(string fileName)
        {
            string path = Server.MapPath("~/App_Data/Resumes/" + fileName);
            byte[] fileBytes = System.IO.File.ReadAllBytes(path);
            string contentType = MimeMapping.GetMimeMapping(path); // 获取 MIME 类型
            return File(fileBytes, contentType, fileName);
        }
    }
}
