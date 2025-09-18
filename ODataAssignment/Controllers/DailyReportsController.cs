using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using ODataRepositories.Models;
using ODataServices;

namespace ODataAssignment.ThangTQ.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DailyReportsController : ODataController
    {
        private readonly IDailyReportsService _dailyReportsService;
        public DailyReportsController(IDailyReportsService dailyReportsService)
        {
            _dailyReportsService = dailyReportsService;
        }

        [HttpGet]
        [EnableQuery]
        public IActionResult Get()
        {
            return Ok(_dailyReportsService.Get());
        }
    }
}
