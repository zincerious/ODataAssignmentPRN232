using Microsoft.AspNetCore.Mvc;
using ODataRepositories.InputFile;
using ODataServices;

namespace ODataAssignment.ThangTQ.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CovidController : ControllerBase
    {
        private readonly ICovidService _covidService;
        public CovidController(ICovidService covidService)
        {
            _covidService = covidService;
        }

        [HttpPost("import/confirmed")]
        public async Task<IActionResult> ImportConfirmed([FromForm] DTOFile file)
        {
            if (file.FileInput == null || file.FileInput.Length == 0)
            {
                return BadRequest("No file uploaded.");
            }

            using var stream = file.FileInput.OpenReadStream();
            await _covidService.ImportConfirmedAsync(stream);

            return Ok("Import confirmed.csv");
        }

        [HttpPost("import/deaths")]
        public async Task<IActionResult> ImportDeaths([FromForm] DTOFile file)
        {
            if (file.FileInput == null || file.FileInput.Length == 0)
            {
                return BadRequest("No file uploaded.");
            }
            using var stream = file.FileInput.OpenReadStream();
            await _covidService.ImportDeathsAsync(stream);
            return Ok("Import deaths.csv");
        }

        [HttpPost("import/recovered")]
        public async Task<IActionResult> ImportRecovered([FromForm] DTOFile file)
        {
            if (file.FileInput == null || file.FileInput.Length == 0)
            {
                return BadRequest("No file uploaded.");
            }
            using var stream = file.FileInput.OpenReadStream();
            await _covidService.ImportRecoveredAsync(stream);
            return Ok("Import recovered.csv");
        }

        [HttpPost("import/daily")]
        public async Task<IActionResult> ImportDailyReports([FromForm] DTOFile file)
        {
            if (file.FileInput == null || file.FileInput.Length == 0)
            {
                return BadRequest("No file uploaded.");
            }

            using var stream = file.FileInput.OpenReadStream();
            await _covidService.ImportDailyReportsAsync(stream);
            return Ok("Import dailyReports.csv");
        }

        [HttpPost("rebuild-daily-reports")]
        public async Task<IActionResult> RebuildDailyReports()
        {
            await _covidService.RebuildDailyReportsAsync();
            return Ok("Rebuild daily reports completed.");
        }

        [HttpGet("treemap")]
        public async Task<IActionResult> GetTreeMap([FromQuery] string type, [FromQuery] DateTime? date)
        {
            var result = await _covidService.GetTreeMapAsync(type, date);
            return Ok(result);
        }
    }
}
