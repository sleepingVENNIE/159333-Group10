using System.Linq;
using System.Web.Mvc;
using AlumniPlatform.Models;
using AlumniPlatform.Models.user; // 添加这个命名空间引用

namespace AlumniPlatform.Controllers
{
    public class SearchController : Controller
    {
        private AlumniNetworkingPlatformContext db = new AlumniNetworkingPlatformContext(); // 使用正确的上下文类名

        [HttpGet]
        public ActionResult GlobalSearch(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
            {
                return View(new SearchResultsViewModel());
            }

            var results = new SearchResultsViewModel
            {
                Keyword = keyword,
                AlumniResults = SearchAlumni(keyword).ToList(),
                StudentResults = SearchStudents(keyword).ToList(),
                EventResults = SearchEvents(keyword).ToList()
            };

            return View(results);
        }

        private IQueryable<Alumni> SearchAlumni(string keyword)
        {
            return db.Alumni.Where(a =>
                a.Name.Contains(keyword) ||
                (a.CurrentCompany != null && a.CurrentCompany.Contains(keyword)) ||
                (a.CurrentPosition != null && a.CurrentPosition.Contains(keyword)) ||
                (a.Industry != null && a.Industry.Contains(keyword)) ||
                (a.Skills != null && a.Skills.Contains(keyword)) ||
                (a.Degree != null && a.Degree.Contains(keyword)) ||
                (a.CareerHistory != null && a.CareerHistory.Contains(keyword)) ||
                a.UniversitycampusID.ToString().Contains(keyword)||
                a.Email.Contains(keyword));
        }

        private IQueryable<Student> SearchStudents(string keyword)
        {
            return db.Students.Where(s =>
                s.Name.Contains(keyword) ||
                (s.StudentID != null && s.StudentID.Contains(keyword)) ||
                (s.Major != null && s.Major.Contains(keyword)) ||
                (s.AcademicInterests != null && s.AcademicInterests.Contains(keyword)) ||
                (s.CareerGoals != null && s.CareerGoals.Contains(keyword)) ||
                s.UniversitycampusID.ToString().Contains(keyword) ||
                s.Email.Contains(keyword));
        }

        private IQueryable<Event> SearchEvents(string keyword)
        {
            return db.Events.Where(e =>
                e.Title.Contains(keyword) ||
                (e.Description != null && e.Description.Contains(keyword)) ||
                (e.Location != null && e.Location.Contains(keyword)) ||
                (e.Category != null && e.Category.Contains(keyword)));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}