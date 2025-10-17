using AlumniPlatform;
using AlumniPlatform.Models;
using AlumniPlatform.Models.user;
using Microsoft.AspNet.Identity.Owin;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

public class StudentsController : Controller
{
    private AlumniNetworkingPlatformContext db = new AlumniNetworkingPlatformContext();
    private ApplicationUserManager _userManager;
    public StudentsController()
    {
    }

    public StudentsController(ApplicationUserManager userManager)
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
    // GET: Students
    // GET: Students
    public ActionResult Index(string searchString, string majorFilter, string campusFilter, string graduationYear)
    {
        // 基础数据集
        var students = db.Students.Include(s => s.Universitycampus).AsQueryable();

        // 搜索（姓名 / 学号 / 用户名）
        if (!string.IsNullOrEmpty(searchString))
        {
            students = students.Where(s =>
                s.Name.Contains(searchString) ||
                s.StudentID.Contains(searchString) ||
                s.UserName.Contains(searchString));
        }

        // 按专业筛选
        if (!string.IsNullOrEmpty(majorFilter))
        {
            students = students.Where(s => s.Major == majorFilter);
        }

        // 按校区筛选
        if (!string.IsNullOrEmpty(campusFilter))
        {
            students = students.Where(s => s.Universitycampus.Name == campusFilter);
        }

        // 按毕业年份筛选
        if (!string.IsNullOrEmpty(graduationYear))
        {
            students = students.Where(s => s.GraduationYear.ToString() == graduationYear);
        }

        // 准备下拉框的数据源
        ViewBag.MajorList = new SelectList(db.Students
            .Select(s => s.Major)
            .Distinct()
            .OrderBy(m => m));

        ViewBag.CampusList = new SelectList(db.Universitycampuses
            .Select(c => c.Name)
            .Distinct()
            .OrderBy(c => c));

        ViewBag.GraduationYears = new SelectList(db.Students
            .Select(s => s.GraduationYear)
            .Distinct()
            .OrderByDescending(y => y));

        // 保留用户输入，返回给页面
        ViewBag.CurrentSearch = searchString;

        return View(students.ToList());
    }


    // GET: Students/Details/5
    public ActionResult Details(string id)
    {
        if (id == null)
        {
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
        // 直接从学生集合中查找
        Student student = db.Students.Find(id);
        if (student == null)
        {
            return HttpNotFound();
        }
        return View(@student);
    }

    // GET: Students/Create
    public ActionResult Create(string userId)
    {
        // 使用一致的ViewBag名称
        ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name");
                
        Student stu = new Student();
        if (!string.IsNullOrEmpty(userId))
        {
            var user = UserManager.FindByIdAsync(userId).Result;
            stu.UserName = user.UserName;
            
        }
        stu.Id = userId;
     
        return View(stu);
    }

    // POST: Students/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Create([Bind(Include = "Id,Name,Email,UserName,StudentID,Major,GraduationYear,AcademicInterests,CareerGoals,UniversitycampusID")] Student student, HttpPostedFileBase avatar)
    {
        if (ModelState.IsValid)
        {
            if (avatar != null && avatar.ContentLength > 0)
            {
                var fileName = Path.GetFileName(avatar.FileName);
                var path = Path.Combine(Server.MapPath("~/Uploads/Student"), fileName);
                avatar.SaveAs(path);
                student.ProfilePictureUrl = "~/Uploads/Student/" + fileName;
            }

            // 添加到学生集合
            db.Students.Add(student);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", student.UniversitycampusID);
        return View(student);
    }

    // GET: Students/Edit/5
    public ActionResult Edit(string id)
    {
        if (id == null)
        {
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
        // 直接从学生集合中查找
        Student student = db.Students.Find(id);
        if (student == null)
        {
            return HttpNotFound();
        }
        ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", student.UniversitycampusID);
        return View(@student);
    }

    // POST: Students/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult Edit(Student student, HttpPostedFileBase avatar)
    {
        if (ModelState.IsValid)
        {
            // 文件上传处理
            if (avatar != null && avatar.ContentLength > 0)
            {
                try
                {
                    string uploadsDir = Server.MapPath("~/Uploads/Student");
                    if (!Directory.Exists(uploadsDir))
                    {
                        Directory.CreateDirectory(uploadsDir);
                    }

                    // 删除旧的头像文件（如果存在）
                    if (!string.IsNullOrEmpty(student.ProfilePictureUrl))
                    {
                        string oldFilePath = Server.MapPath(student.ProfilePictureUrl);
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatar.FileName);
                    string filePath = Path.Combine(uploadsDir, fileName);

                    avatar.SaveAs(filePath);
                    student.ProfilePictureUrl = "~/Uploads/Student/" + fileName;
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "文件上传失败: " + ex.Message);
                    ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", student.UniversitycampusID);
                    return View(student);
                }
            }

            db.Entry(student).State = EntityState.Modified;
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        ViewBag.CampusID = new SelectList(db.Universitycampuses, "ID", "Name", student.UniversitycampusID);
        return View(student);
    }

    // GET: Students/Delete/5
    public ActionResult Delete(string id)
    {
        if (id == null)
        {
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
        // 直接从学生集合中查找
        Student student = db.Students.Find(id);
        if (student == null)
        {
            return HttpNotFound();
        }
        return View(@student);
    }

    // POST: Students/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public ActionResult DeleteConfirmed(string id)
    {
        Student student = db.Students.Find(id);
        if (student == null)
        {
            return HttpNotFound();
        }

        // 删除相关导师关系
        var mentorships = db.Mentorships.Where(m => m.Student.Id == id).ToList();
        db.Mentorships.RemoveRange(mentorships);

        // 删除相关活动参与记录
        var eventAttendances = db.EventAttendances.Where(e => e.User.Id == id).ToList();
        db.EventAttendances.RemoveRange(eventAttendances);

        // 删除学生
        db.Students.Remove(student);

        try
        {
            db.SaveChanges();
        }
        catch (Exception ex)
        {
            // 处理可能的异常
            ModelState.AddModelError("", "Delete failed: " + ex.Message);
            return View("Delete", student);
        }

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
    public ActionResult Only()
    {        // 只获取学生用户
        var students = db.Students.Include(s => s.Universitycampus).ToList();
        return View(@students);
    }


}