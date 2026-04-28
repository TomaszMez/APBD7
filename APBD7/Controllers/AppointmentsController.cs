using APBD7.DTOs;
using APBD7.Enums;
using APBD7.Services;
using Microsoft.AspNetCore.Mvc;

namespace APBD7.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly AppointmentService _service;
    
    public AppointmentsController(AppointmentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAppointments([FromQuery] string? status, [FromQuery] string? patientLastName)
    {
        return Ok(await _service.GetAppointments(status, patientLastName));
    }

    [HttpGet("{idAppointment}")]
    public async Task<IActionResult> GetAppointments(int idAppointment)
    {
        var result = await _service.GetDetailedAppointment(idAppointment);
        return result == null ? NotFound() : Ok(result);
    }
    
    [HttpPost]
    public async Task<IActionResult> CreateAppointment(CreateAppointmentRequestDto dto)
    {
        var result = await _service.CreateAppointment(dto);
    
        return result switch
        {
            CreateAppointmentResult.Created => Created(),
            CreateAppointmentResult.PatientNotFound => NotFound(new ErrorResponseDto {Message = "Pacjent nie istnieje"}),
            CreateAppointmentResult.PatientInactive => BadRequest(new ErrorResponseDto {Message = "Pacjent jest nieaktywny"}),
            CreateAppointmentResult.DoctorNotFound => NotFound(new ErrorResponseDto {Message = "Lekarz nie istnieje"}),
            CreateAppointmentResult.DoctorInactive => BadRequest(new ErrorResponseDto {Message = "Lekarz jest nieaktywny"}),
            CreateAppointmentResult.DateInPast => BadRequest(new ErrorResponseDto {Message = "Data nie moze byc w przeszlosci"}),
            CreateAppointmentResult.InvalidReason => BadRequest(new ErrorResponseDto {Message = "Powod wizyty musi miec miec maksymalnie 250 znakow i nie moze byc pusty"}),
            CreateAppointmentResult.Conflict => Conflict(new ErrorResponseDto {Message = "Lekarz juz ma wizyte o tej dacie"}),
            _ => BadRequest(new ErrorResponseDto {Message = "Bledne zadanie"})
        };
    }
    
    [HttpPut("{idAppointment}")]
    public async Task<IActionResult> UpdateAppointment(int idAppointment, UpdateAppointmentRequestDto dto)
    {
        var result = await _service.UpdateAppointment(idAppointment, dto);
    
        return result switch
        {
            UpdateAppointmentResult.Updated => Ok(),
            UpdateAppointmentResult.NotFound => NotFound(new ErrorResponseDto {Message = "Nie ma takiej wizyty"}),
            UpdateAppointmentResult.PatientNotFound => NotFound(new ErrorResponseDto {Message = "Pacjent nie istnieje"}),
            UpdateAppointmentResult.PatientInactive => BadRequest(new ErrorResponseDto {Message = "Pacjent jest nieaktywny"}),
            UpdateAppointmentResult.DoctorNotFound => NotFound(new ErrorResponseDto {Message = "Lekarz nie istnieje"}),
            UpdateAppointmentResult.DoctorInactive => BadRequest(new ErrorResponseDto {Message = "Lekarz jest nieaktywny"}),
            UpdateAppointmentResult.DateInPast => BadRequest(new ErrorResponseDto {Message = "Data nie moze byc w przeszlosci"}),
            UpdateAppointmentResult.InvalidReason => BadRequest(new ErrorResponseDto {Message = "Powod wizyty musi miec miec maksymalnie 250 znakow i nie moze byc pusty"}),
            UpdateAppointmentResult.InvalidInternalNotes => BadRequest(new ErrorResponseDto {Message = "Notatka nie moze miec wiecej niz 500 znakow"}),
            UpdateAppointmentResult.InvalidStatus => BadRequest(new ErrorResponseDto {Message = "Nieprawidlowy status"}),
            UpdateAppointmentResult.CompletedDateChange => Conflict(new ErrorResponseDto {Message = "Ta wizyta juz sie zakonczyla"}),
            UpdateAppointmentResult.Conflict => Conflict(new ErrorResponseDto {Message = "Lekarz juz ma wizyte o tej dacie"}),
            _ => BadRequest(new ErrorResponseDto {Message = "Bledne zadanie"})
        };
    }
    
    [HttpDelete("{idAppointment}")]
    public async Task<IActionResult> DeleteAppointment(int idAppointment)
    {
        var result = await _service.DeleteAppointment(idAppointment);
    
        return result switch
        {
            DeleteAppointmentResult.Deleted => NoContent(),
            DeleteAppointmentResult.NotFound => NotFound(new ErrorResponseDto { Message = "Nie ma takiej wizyty" }),
            DeleteAppointmentResult.Conflict => Conflict(new ErrorResponseDto { Message = "Ta wizyta juz sie zakonczyla" }),
            _ => BadRequest(new ErrorResponseDto { Message = "Bledne zadanie" })
        };
    }
    
}