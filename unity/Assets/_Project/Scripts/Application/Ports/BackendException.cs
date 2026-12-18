using System;
using System.Collections.Generic;

namespace DaoTriThuc.Application.Ports
{
    public sealed class BackendException : Exception
    {
        public BackendException(string code, int httpStatus, string? detailsJson)
            : base(code)
        {
            Code = code;
            HttpStatus = httpStatus;
            DetailsJson = detailsJson;
        }

        public string Code { get; }
        public int HttpStatus { get; }
        public string? DetailsJson { get; }
    }

    public record BackendError(string Code, string Message, IReadOnlyDictionary<string, object?>? Details = null);
    public record BackendErrorResponse(BackendError Error);
}
