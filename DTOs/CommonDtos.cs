namespace Game_backend_Thithu2.DTOs;

public class ErrorResponseDto
{
    public string Message { get; set; } = null!;

    public ErrorResponseDto() { }
    public ErrorResponseDto(string message)
    {
        Message = message;
    }
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
