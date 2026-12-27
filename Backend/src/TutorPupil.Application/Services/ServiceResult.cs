namespace TutorPupil.Application.Services;

/// <summary>Причина неуспеха операции сервиса.</summary>
public enum ServiceErrorKind
{
    NotFound,
    Forbidden,
    Conflict,
    NotImplemented,
    BadRequest
}

/// <summary>Результат операции сервиса без полезного значения.</summary>
/// <param name="Error">Причина неуспеха; null при успехе.</param>
/// <param name="Detail">Пояснение для клиента.</param>
public sealed record ServiceResult(ServiceErrorKind? Error, string? Detail)
{
    public bool IsSuccess => Error is null;

    public static ServiceResult Ok() => new(null, null);

    public static ServiceResult Fail(ServiceErrorKind error, string detail) => new(error, detail);

    public static ServiceResult NotFound(string detail) => Fail(ServiceErrorKind.NotFound, detail);

    public static ServiceResult Forbidden(string detail) => Fail(ServiceErrorKind.Forbidden, detail);

    public static ServiceResult Conflict(string detail) => Fail(ServiceErrorKind.Conflict, detail);

    public static ServiceResult NotImplemented(string detail) => Fail(ServiceErrorKind.NotImplemented, detail);

    public static ServiceResult BadRequest(string detail) => Fail(ServiceErrorKind.BadRequest, detail);
}

/// <summary>Результат операции сервиса с полезным значением.</summary>
/// <typeparam name="T">Тип значения.</typeparam>
/// <param name="Value">Значение при успехе.</param>
/// <param name="Error">Причина неуспеха; null при успехе.</param>
/// <param name="Detail">Пояснение для клиента.</param>
public sealed record ServiceResult<T>(T? Value, ServiceErrorKind? Error, string? Detail)
{
    public bool IsSuccess => Error is null;

    public static ServiceResult<T> Ok(T value) => new(value, null, null);

    public static ServiceResult<T> Fail(ServiceErrorKind error, string detail) => new(default, error, detail);

    public static ServiceResult<T> NotFound(string detail) => Fail(ServiceErrorKind.NotFound, detail);

    public static ServiceResult<T> Forbidden(string detail) => Fail(ServiceErrorKind.Forbidden, detail);

    public static ServiceResult<T> Conflict(string detail) => Fail(ServiceErrorKind.Conflict, detail);

    public static ServiceResult<T> NotImplemented(string detail) => Fail(ServiceErrorKind.NotImplemented, detail);

    public static ServiceResult<T> BadRequest(string detail) => Fail(ServiceErrorKind.BadRequest, detail);
}
