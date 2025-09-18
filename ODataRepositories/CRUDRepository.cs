using Microsoft.EntityFrameworkCore;
using ODataRepositories.Models;

namespace ODataRepositories
{
    public class CRUDRepository<T> where T : class
    {
        private readonly ODataAssignmentContext _context;
        public CRUDRepository(ODataAssignmentContext context)
        {
            _context = context;
        }

        public async Task<List<T>> GetAllAsync()
        {
            return await _context.Set<T>().ToListAsync();
        }

        public async Task<T?> GetByIdAsync(object id)
        {
            return await _context.Set<T>().FindAsync(id);
        }

        public async Task AddAsync(T entity)
        {
            await _context.Set<T>().AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(T entity)
        {
            _context.Set<T>().Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(object id)
        {
            var entity = await GetByIdAsync(id);
            if (entity != null)
            {
                _context.Set<T>().Remove(entity);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task AddRangeAsync(IEnumerable<T> entities)
        {
            await _context.Set<T>().AddRangeAsync(entities);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateRangeAsync(IEnumerable<T> entities)
        {
            _context.Set<T>().UpdateRange(entities);
            await _context.SaveChangesAsync();
        }

        public void TurnOffTracking()
        {
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
        }

        public void TurnOnTracking()
        {
            _context.ChangeTracker.AutoDetectChangesEnabled = true;
        }

        public void ClearCache()
        {
            _context.ChangeTracker.Clear();
        }
    }
}
