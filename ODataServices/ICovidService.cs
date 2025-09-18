namespace ODataServices
{
    public interface ICovidService
    {
        Task ImportConfirmedAsync(Stream stream);
        Task ImportDeathsAsync(Stream stream);
        Task ImportRecoveredAsync(Stream stream);
        Task ImportDailyReportsAsync(Stream stream);
        Task RebuildDailyReportsAsync();
        Task<object> GetTreeMapAsync(string type, DateTime? date);
    }
}
