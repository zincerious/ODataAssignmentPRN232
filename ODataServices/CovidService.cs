using CsvHelper;
using Microsoft.EntityFrameworkCore;
using ODataRepositories;
using ODataRepositories.Models;
using System.Data;
using System.Globalization;

namespace ODataServices
{
    public class CovidService : ICovidService
    {
        private readonly LocationRepository _locationRepository;
        private readonly DailyReportRepository _dailyReportRepository;
        private readonly TimeseriesRepository _timeseriesRepository;

        public CovidService(LocationRepository locationRepository, DailyReportRepository dailyReportRepository, TimeseriesRepository timeseriesRepository)
        {
            _locationRepository = locationRepository;
            _dailyReportRepository = dailyReportRepository;
            _timeseriesRepository = timeseriesRepository;
        }

        private async Task ImportDataAsync(Stream stream, Action<Timeseries, long> setValueAction, bool insertIfNotExists)
        {
            _timeseriesRepository.TurnOffTracking();

            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            var records = new List<Dictionary<string, string>>();
            using (var dr = new CsvDataReader(csv))
            {
                var dt = new DataTable();
                dt.Load(dr);
                foreach (DataRow row in dt.Rows)
                {
                    var dict = dt.Columns.Cast<DataColumn>()
                                 .ToDictionary(c => c.ColumnName, c => row[c].ToString());
                    records.Add(dict!);
                }
            }

            var batchSize = 1000;
            var counter = 0;

            var locationDict = new Dictionary<string, Location>();
            var timeseriesDict = new Dictionary<(int locationId, DateTime date), Timeseries>();

            var toInsert = new List<Timeseries>();
            var toUpdate = new List<Timeseries>();

            foreach (var record in records)
            {
                string province = record["Province/State"];
                string country = record["Country/Region"];

                if (!double.TryParse(record["Lat"], out double latitude) ||
                    !double.TryParse(record["Long"], out double longitude))
                {
                    continue;
                }

                string locKey = $"{province}|{country}";

                if (!locationDict.TryGetValue(locKey, out var location))
                {
                    location = await _locationRepository.GetByNameAsync(province, country);
                    if (location == null && insertIfNotExists)
                    {
                        location = new Location
                        {
                            ProvinceState = province,
                            CountryRegion = country,
                            Lat = latitude,
                            Long = longitude,
                        };
                        await _locationRepository.AddAsync(location);
                        await _locationRepository.SaveChangesAsync();
                    }

                    if (location == null)
                        continue;

                    locationDict[locKey] = location;

                    _timeseriesRepository.TurnOnTracking();
                    var existingTs = await _timeseriesRepository.GetByLocationId(location.Id);
                    foreach (var ts in existingTs)
                    {
                        if (ts.ReportDate.HasValue)
                        {
                            var utcDate = DateTime.SpecifyKind(ts.ReportDate.Value.Date, DateTimeKind.Utc);
                            ts.ReportDate = utcDate;
                            timeseriesDict[(location.Id, utcDate)] = ts;
                        }
                    }
                }

                foreach (var header in record.Keys)
                {
                    if (DateTime.TryParseExact(
                            header,
                            new[] { "M/d/yy", "MM/dd/yy", "M/d/yyyy", "MM/dd/yyyy" },
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime date))
                    {
                        var utcDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);

                        if (long.TryParse(record[header], out var value))
                        {
                            var key = (location.Id, utcDate);

                            if (!timeseriesDict.TryGetValue(key, out var ts))
                            {
                                if (insertIfNotExists)
                                {
                                    ts = new Timeseries
                                    {
                                        LocationId = location.Id,
                                        ReportDate = utcDate
                                    };
                                    setValueAction(ts, value);
                                    toInsert.Add(ts);
                                }
                            }
                            else
                            {
                                setValueAction(ts, value);
                                toUpdate.Add(ts);
                            }
                        }
                    }
                }

                counter++;
                if (counter % batchSize == 0)
                {
                    if (toInsert.Any())
                    {
                        await _timeseriesRepository.AddRangeAsync(toInsert);
                        toInsert.Clear();
                    }

                    if (toUpdate.Any())
                    {
                        await _timeseriesRepository.UpdateRangeAsync(toUpdate);
                        toUpdate.Clear();
                    }

                    await _timeseriesRepository.SaveChangesAsync();
                    _timeseriesRepository.ClearCache();
                }
            }

            if (toInsert.Any())
                await _timeseriesRepository.AddRangeAsync(toInsert);

            if (toUpdate.Any())
                await _timeseriesRepository.UpdateRangeAsync(toUpdate);

            _timeseriesRepository.TurnOnTracking();
            await _timeseriesRepository.SaveChangesAsync();
        }

        public async Task ImportConfirmedAsync(Stream stream)
        {
            await ImportDataAsync(stream, (ts, value) => ts.Confirmed = value, insertIfNotExists: true);
        }

        public async Task ImportDeathsAsync(Stream stream)
        {
            await ImportDataAsync(stream, (ts, value) => ts.Deaths = value, insertIfNotExists: true);
        }

        public async Task ImportRecoveredAsync(Stream stream)
        {
            await ImportDataAsync(stream, (ts, value) => ts.Recovered = value, insertIfNotExists: true);
        }

        public async Task RebuildDailyReportsAsync()
        {
            var timeseriesList = await _timeseriesRepository.GetAllWithLocationAsync();

            var dailyReports = new List<DailyReport>();

            foreach (var ts in timeseriesList)
            {
                if (ts.Location == null) continue;

                dailyReports.Add(new DailyReport
                {
                    ProvinceState = ts.Location.ProvinceState,
                    CountryRegion = ts.Location.CountryRegion,
                    LastUpdate = ts.ReportDate ?? DateTime.UtcNow,
                    Lat = ts.Location.Lat,
                    Long = ts.Location.Long,
                    Confirmed = ts.Confirmed,
                    Deaths = ts.Deaths,
                    Recovered = ts.Recovered,
                    Active = ts.Confirmed - ts.Deaths - (ts.Recovered ?? 0),
                    CombinedKey = $"{ts.Location.ProvinceState}, {ts.Location.CountryRegion}"
                });
            }

            const int batchSize = 1000;
            for (int i = 0; i < dailyReports.Count; i += batchSize)
            {
                var batch = dailyReports.Skip(i).Take(batchSize).ToList();
                await _dailyReportRepository.AddRangeAsync(batch);
                await _dailyReportRepository.SaveChangesAsync();
            }

            Console.WriteLine("Rebuild daily_reports completed.");
        }

        public async Task ImportDailyReportsAsync(Stream stream)
        {
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            var records = new List<Dictionary<string, string>>();
            using (var dr = new CsvDataReader(csv))
            {
                var dt = new DataTable();
                dt.Load(dr);
                foreach (DataRow row in dt.Rows)
                {
                    var dict = dt.Columns.Cast<DataColumn>()
                                 .ToDictionary(c => c.ColumnName, c => row[c]?.ToString() ?? string.Empty);
                    records.Add(dict);
                }
            }

            foreach (var record in records)
            {
                var daily = new DailyReport
                {
                    Fips = record.GetValueOrDefault("FIPS"),
                    Admin2 = record.GetValueOrDefault("Admin2"),
                    ProvinceState = record.GetValueOrDefault("Province_State"),
                    CountryRegion = record.GetValueOrDefault("Country_Region"),
                    LastUpdate = ParseLastUpdate(record["Last_Update"]),
                    Lat = double.TryParse(record.GetValueOrDefault("Lat"), out var lat) ? lat : 0,
                    Long = double.TryParse(record.GetValueOrDefault("Long_"), out var lng) ? lng : 0,
                    Confirmed = long.TryParse(record.GetValueOrDefault("Confirmed"), out var c) ? c : 0,
                    Deaths = long.TryParse(record.GetValueOrDefault("Deaths"), out var d) ? d : 0,
                    Recovered = long.TryParse(record.GetValueOrDefault("Recovered"), out var r) ? r : 0,
                    Active = long.TryParse(record.GetValueOrDefault("Active"), out var a) ? a : 0,
                    CombinedKey = record.GetValueOrDefault("Combined_Key")
                };

                await _dailyReportRepository.AddAsync(daily);
            }

            await _dailyReportRepository.SaveChangesAsync();
        }

        private DateTime ParseLastUpdate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return DateTime.MinValue;

            if (double.TryParse(value, out double oaDate))
            {
                try
                {
                    return DateTime.FromOADate(oaDate);
                }
                catch
                {
                    return DateTime.MinValue;
                }
            }

            if (DateTime.TryParse(value, out var dt))
            {
                return DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
            }

            return DateTime.MinValue;
        }

        public async Task<object> GetTreeMapAsync(string type, DateTime? date)
        {
            date ??= await _dailyReportRepository.GetAllDailyReportsAsync().MaxAsync(x => x.LastUpdate);

            var reports = await _dailyReportRepository.GetAllDailyReportsAsync()
                            .Where(x => x.LastUpdate!.Value.Date == date!.Value.Date)
                            .Select(x => new
                            {
                                x.CountryRegion,
                                x.Confirmed,
                                x.Deaths,
                                x.Recovered,
                                x.Active
                            })
                            .ToListAsync();

            Dictionary<string, long> prevConfirmed = new();

            if (type.ToLower() == "dailyIncrease")
            {
                var prevDate = date.Value.AddDays(-1).Date;
                var reportsPrev = await _dailyReportRepository.GetAllDailyReportsAsync()
                                        .Where(x => x.LastUpdate!.Value.Date == prevDate)
                                        .Select(x => new
                                        {
                                            x.CountryRegion, x.Confirmed
                                        })
                                        .ToListAsync();
            }

            var grouped = reports.GroupBy(x => x.CountryRegion)
                                 .Select(g => new
                                 {
                                     Country = g.Key,
                                     Value = type.ToLower() == "deaths" ? g.Sum(x => x.Deaths ?? 0) :
                                             type.ToLower() == "recovered" ? g.Sum(x => x.Recovered ?? 0) :
                                             type.ToLower() == "active" ? g.Sum(x => x.Active ?? 0) :
                                             type.ToLower() == "dailyIncrease" ? 
                                                (g.Sum(x => x.Confirmed ?? 0) - (prevConfirmed.ContainsKey(g.Key) ? prevConfirmed[g.Key] : 0)) :
                                             g.Sum(x => x.Confirmed ?? 0)
                                 })
                                 .OrderByDescending(x => x.Value)
                                 .ToList();

            var total = grouped.Sum(x => x.Value);

            var data = grouped.Select(x => new
            {
                country = x.Country,
                cases = x.Value,
                percent = total > 0 ? Math.Round(x.Value * 100.0 / total, 2) : 0
            }).OrderByDescending(x => x.cases).ToList();

            return new { total, data };
        }
    }
}
