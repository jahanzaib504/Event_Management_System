using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Backend.Application.Dtos.Api
{
    public class ApiResponse<T>
    {
        public bool Success => true;
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;

        public T? Data { get; set; }

        public static ApiResponse<T> Create(T? data, int statusCode, string message) =>
            new()
            {
                StatusCode = statusCode,
                Message = message,
                Data = data
            };
    }

    public class ApiResponse
    {
        public bool Success => true;
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;

        public static ApiResponse Create(int statusCode, string message) =>
            new()
            {
                StatusCode = statusCode,
                Message = message
            };
    }
}
