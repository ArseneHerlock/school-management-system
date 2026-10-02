using Microsoft.AspNetCore.Mvc;
using ParentService.Application.DTOs;
using ParentService.Application.Exceptions;
using ParentService.Application.Interfaces;

namespace ParentService.API.Controllers;

[ApiController]
[Route("api/parents")]
public class ParentsController : ControllerBase
{
    private readonly IParentService _parentService;

    public ParentsController(IParentService parentService)
    {
        _parentService = parentService;
    }

    /// <summary>
    /// Tra cứu danh sách phụ huynh
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await _parentService.GetAllAsync(search, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Tra cứu thông tin chi tiết phụ huynh theo ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _parentService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Thêm thông tin phụ huynh mới
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateParentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _parentService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Cập nhật thông tin phụ huynh theo ID
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateParentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _parentService.UpdateAsync(id, dto, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
