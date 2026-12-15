using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace HRS.Application.IRepositories
{
    public interface IRepository<T> where T : class
    {
        Task<bool> CreateAsync(T entity);
        Task<bool> EditAsync(T entity);
        Task<bool> DeleteAsync(T entity);

        Task<IEnumerable<T>> GetAsync(
            Expression<Func<T, bool>>? expression = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool tracked = true,
            int? skip = null,
            int? take = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            bool ignoreFilter = false);

        Task<T?> GetOneAsync(
            Expression<Func<T, bool>>? expression = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool tracked = true,
            bool ignoreFilter = false);

        IQueryable<T> GetQueryable(
            Expression<Func<T, bool>>? expression = null,
            Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
            bool tracked = true,
            bool ignoreFilter = false);

        Task<int> CountAsync(Expression<Func<T, bool>>? filter = null);
        Task<bool> CommitAsync();
        Task<bool> CreateAllAsync(IEnumerable<T> entities);
        Task<bool> EditAllAsync(IEnumerable<T> entities);
        Task<bool> DeleteAllAsync(IEnumerable<T> entities);
    }
}
