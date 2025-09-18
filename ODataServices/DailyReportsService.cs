using ODataRepositories;
using ODataRepositories.Models;

namespace ODataServices
{
    public class DailyReportsService : IDailyReportsService
    {
        private readonly DailyReportRepository _repository;
        public DailyReportsService(DailyReportRepository repository)
        {
            _repository = repository;
        }

        public IQueryable<DailyReport> Get()
        {
            return _repository.GetAllDailyReportsAsync();
        }
    }
}
