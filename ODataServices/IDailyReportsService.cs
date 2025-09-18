using ODataRepositories.Models;

namespace ODataServices
{
    public interface IDailyReportsService
    {
        IQueryable<DailyReport> Get();
    }
}
