using AutoMapper;
using BeautySalon.Api.Common;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services;

/// <summary>Узагальнений контракт CRUD-сервісу, з яким працюють контролери.</summary>
public interface ICrudService<TCreate, TUpdate, TResponse>
{
    Task<List<TResponse>> GetAllAsync();
    Task<TResponse> GetByIdAsync(string id);
    Task<TResponse> CreateAsync(TCreate dto);
    Task<TResponse> UpdateAsync(string id, TUpdate dto);
    Task DeleteAsync(string id);
}

/// <summary>
/// Базова реалізація CRUD у Service Layer: завантаження через репозиторій,
/// мапінг AutoMapper та точки розширення для перевірки бізнес-правил.
/// </summary>
public abstract class CrudService<TEntity, TCreate, TUpdate, TResponse>(
    IRepository<TEntity> repository, IMapper mapper)
    : ICrudService<TCreate, TUpdate, TResponse>
    where TEntity : class, IEntity
{
    protected readonly IRepository<TEntity> Repository = repository;
    protected readonly IMapper Mapper = mapper;

    protected abstract string EntityName { get; }

    public virtual async Task<List<TResponse>> GetAllAsync() =>
        Mapper.Map<List<TResponse>>(await Repository.GetAllAsync());

    public virtual async Task<TResponse> GetByIdAsync(string id) =>
        Mapper.Map<TResponse>(await GetEntityOrThrowAsync(id));

    public virtual async Task<TResponse> CreateAsync(TCreate dto)
    {
        var entity = Mapper.Map<TEntity>(dto);
        await ValidateAsync(entity, isNew: true);
        await Repository.CreateAsync(entity);
        return Mapper.Map<TResponse>(entity);
    }

    public virtual async Task<TResponse> UpdateAsync(string id, TUpdate dto)
    {
        var entity = await GetEntityOrThrowAsync(id);
        Mapper.Map(dto, entity);
        await ValidateAsync(entity, isNew: false);
        await Repository.UpdateAsync(entity);
        return Mapper.Map<TResponse>(entity);
    }

    public virtual async Task DeleteAsync(string id)
    {
        await GetEntityOrThrowAsync(id);
        await EnsureCanDeleteAsync(id);
        await Repository.DeleteAsync(id);
    }

    protected async Task<TEntity> GetEntityOrThrowAsync(string id) =>
        await Repository.GetByIdAsync(id)
        ?? throw new NotFoundException($"{EntityName} з Id '{id}' не знайдено");

    /// <summary>Перевірка бізнес-правил перед збереженням (перевизначається нащадками).</summary>
    protected virtual Task ValidateAsync(TEntity entity, bool isNew) => Task.CompletedTask;

    /// <summary>Перевірка можливості видалення (перевизначається нащадками).</summary>
    protected virtual Task EnsureCanDeleteAsync(string id) => Task.CompletedTask;
}
