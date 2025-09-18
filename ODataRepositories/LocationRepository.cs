using Microsoft.EntityFrameworkCore;
using ODataRepositories.Models;

namespace ODataRepositories
{
    public class LocationRepository : CRUDRepository<Location>
    {
        private readonly ODataAssignmentContext _context;
        public LocationRepository(ODataAssignmentContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Location?> GetByNameAsync(string province, string country)
        {
            return await _context.Locations.FirstOrDefaultAsync(l => l.ProvinceState == province && l.CountryRegion == country);
        }
    }
}
