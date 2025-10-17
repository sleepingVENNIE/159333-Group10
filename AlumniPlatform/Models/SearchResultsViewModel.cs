using AlumniPlatform.Models.user;
using System.Collections.Generic;

namespace AlumniPlatform.Models
{
    public class SearchResultsViewModel
    {
        public string Keyword { get; set; }
        public IEnumerable<Alumni> AlumniResults { get; set; }
        public IEnumerable<Student> StudentResults { get; set; }
        public IEnumerable<Event> EventResults { get; set; }

        public SearchResultsViewModel()
        {
            AlumniResults = new List<Alumni>();
            StudentResults = new List<Student>();
            EventResults = new List<Event>();
        }
    }
}