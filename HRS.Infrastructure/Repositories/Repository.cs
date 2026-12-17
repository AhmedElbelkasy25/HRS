using HRS.Application.IRepositories;
using HRS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace HRS.Infrastructure.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly DbSet<T> _dbSet;
        private readonly ApplicationDbContext _context;

        public Repository(ApplicationDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
        }

        public async Task<bool> CreateAsync(T entity)
        {
            try
            {
                await _dbSet.AddAsync(entity);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
                return false;
            }
        }

        public async Task<bool> EditAsync(T entity)
        {
            try
            {
                _dbSet.Update(entity);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteAsync(T entity)
        {
            try
            {
                _dbSet.Remove(entity);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
                throw;
            }
        }

        public async Task<IEnumerable<T>> GetAsync(
            Expression<Func<T, bool>>? expression = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool tracked = true,
            int? skip = null,
            int? take = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            bool ignoreFilter = false)
        {
            IQueryable<T> entities = _dbSet;

            if (ignoreFilter)
            {
                entities = entities.IgnoreQueryFilters();
            }

            if (expression is not null)
            {
                entities = entities.Where(expression);
            }

            if (include is not null)
            {
                entities = include(entities);
            }

            if (orderBy is not null)
            {
                entities = orderBy(entities);
            }

            if (!tracked)
            {
                entities = entities.AsNoTracking();
            }

            if (skip is not null)
            {
                entities = entities.Skip(skip.Value);
            }

            if (take is not null)
            {
                entities = entities.Take(take.Value);
            }

            return await entities.ToListAsync();
        }

        public async Task<T?> GetOneAsync(
            Expression<Func<T, bool>>? expression = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool tracked = true,
            bool ignoreFilter = false)
        {
            IQueryable<T> entities = _dbSet;

            if (ignoreFilter)
            {
                entities = entities.IgnoreQueryFilters();
            }

            if (expression is not null)
            {
                entities = entities.Where(expression);
            }

            if (include is not null)
            {
                entities = include(entities);
            }

            if (!tracked)
            {
                entities = entities.AsNoTracking();
            }

            return await entities.FirstOrDefaultAsync();
        }

        public IQueryable<T> GetQueryable(
            Expression<Func<T, bool>>? expression = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool tracked = true,
            bool ignoreFilter = false)
        {
            IQueryable<T> entities = _dbSet;

            if (ignoreFilter)
            {
                entities = entities.IgnoreQueryFilters();
            }

            if (!tracked)
            {
                entities = entities.AsNoTracking();
            }

            if (include is not null)
            {
                entities = include(entities);
            }

            if (expression is not null)
            {
                entities = entities.Where(expression);
            }

            return entities;
        }

        public async Task<int> CountAsync(Expression<Func<T, bool>>? filter = null)
        {
            IQueryable<T> query = _dbSet;
            if (filter != null)
            {
                query = query.Where(filter);
            }

            return await query.CountAsync();
        }

        public async Task<bool> CommitAsync()
        {
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CreateAllAsync(IEnumerable<T> entities)
        {
            try
            {
                await _dbSet.AddRangeAsync(entities);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
                return false;
            }
        }

        public async Task<bool> EditAllAsync(IEnumerable<T> entities)
        {
            try
            {
                _dbSet.UpdateRange(entities);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteAllAsync(IEnumerable<T> entities)
        {
            try
            {
                _dbSet.RemoveRange(entities);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
                throw;
            }
        }
    }
}
