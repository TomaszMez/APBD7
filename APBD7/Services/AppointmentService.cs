using APBD7.DTOs;
using APBD7.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace APBD7.Services;

public class AppointmentService
{
    private readonly IConfiguration _configuration;
    
    public AppointmentService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<List<AppointmentListDto>> GetAppointments(string? status, string? patientLastName)
    {
        var result = new List<AppointmentListDto>(); 
        
        await using var connection = new SqlConnection(_configuration.GetConnectionString("Default"));
        await connection.OpenAsync();

        var sql =
            "SELECT\n    a.IdAppointment,\n    a.AppointmentDate,\n    a.Status,\n    a.Reason,\n    p.FirstName + N' ' + p.LastName AS PatientFullName,\n    p.Email AS PatientEmail\nFROM dbo.Appointments a\nJOIN dbo.Patients p ON p.IdPatient = a.IdPatient\nWHERE (@Status IS NULL OR a.Status = @Status)\n  AND (@PatientLastName IS NULL OR p.LastName = @PatientLastName)\nORDER BY a.AppointmentDate;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Status", status == null ? DBNull.Value : status);
        command.Parameters.AddWithValue("@PatientLastName", patientLastName == null ? DBNull.Value : patientLastName);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var dto = new AppointmentListDto
            {
                IdAppointment = reader.GetInt32(reader.GetOrdinal("IdAppointment")),
                AppointmentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Reason = reader.GetString(reader.GetOrdinal("Reason")),
                PatientFullName = reader.GetString(reader.GetOrdinal("PatientFullName")),
                PatientEmail = reader.GetString(reader.GetOrdinal("PatientEmail"))
            };

            result.Add(dto);
        }
        
        return result;
    }
    
    public async Task<AppointmentDetailsDto?> GetDetailedAppointment(int id)
    {
        await using var connection = new SqlConnection(_configuration.GetConnectionString("Default"));
        await connection.OpenAsync();

        var sql =
            "SELECT\n    a.IdAppointment,\n    a.AppointmentDate,\n    a.Status,\n    a.Reason,\n    a.InternalNotes,\n    p.FirstName + N' ' + p.LastName AS PatientFullName,\n    p.Email AS PatientEmail,\n    d.FirstName + N' ' + d.LastName As DoctorFullName,\n    d.LicenseNumber AS DoctorLicenseNumber,\n    s.Name AS SpecializationName\nFROM dbo.Appointments a\nJOIN dbo.Patients p ON p.IdPatient = a.IdPatient\nJOIN dbo.Doctors d ON d.IdDoctor = a.IdDoctor\nJOIN dbo.Specializations s ON d.IdSpecialization = s.IdSpecialization\nWHERE @Id = a.IdAppointment;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);

        await using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            var dto = new AppointmentDetailsDto
            {
                IdAppointment = reader.GetInt32(reader.GetOrdinal("IdAppointment")),
                AppointmentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Reason = reader.GetString(reader.GetOrdinal("Reason")),
                InternalNotes = reader.IsDBNull(reader.GetOrdinal("InternalNotes")) ? null : reader.GetString(reader.GetOrdinal("InternalNotes")),
                PatientFullName = reader.GetString(reader.GetOrdinal("PatientFullName")),
                PatientEmail = reader.GetString(reader.GetOrdinal("PatientEmail")),
                DoctorFullName = reader.GetString(reader.GetOrdinal("DoctorFullName")),
                DoctorLicenseNumber = reader.GetString(reader.GetOrdinal("DoctorLicenseNumber")),
                SpecializationName = reader.GetString(reader.GetOrdinal("SpecializationName"))
            };

            return dto;
        }
        return null;
    }
    
    public async Task<CreateAppointmentResult> CreateAppointment(CreateAppointmentRequestDto dto)
    {
        if (dto.AppointmentDate <= DateTime.Now) return CreateAppointmentResult.DateInPast;
    
        if (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Length > 250) return CreateAppointmentResult.InvalidReason;
    
        await using var connection = new SqlConnection(_configuration.GetConnectionString("Default"));
        await connection.OpenAsync();
    
        var patientSql =
            "SELECT IsActive\nFROM dbo.Patients\nWHERE IdPatient = @IdPatient;";
        await using var patientCommand = new SqlCommand(patientSql, connection);
        patientCommand.Parameters.AddWithValue("@IdPatient", dto.IdPatient);
    
        var patientResult = await patientCommand.ExecuteScalarAsync();
    
        if (patientResult == null) return CreateAppointmentResult.PatientNotFound;
        if (!(bool)patientResult) return CreateAppointmentResult.PatientInactive;
    
        var doctorSql =
            "SELECT IsActive\nFROM dbo.Doctors\nWHERE IdDoctor = @IdDoctor;";
        await using var doctorCommand = new SqlCommand(doctorSql, connection);
        doctorCommand.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
    
        var doctorResult = await doctorCommand.ExecuteScalarAsync();
    
        if (doctorResult == null) return CreateAppointmentResult.DoctorNotFound;
        if (!(bool)doctorResult) return CreateAppointmentResult.DoctorInactive;
    
        var conflictSql =
            "SELECT COUNT(1)\nFROM dbo.Appointments\nWHERE IdDoctor = @IdDoctor\n  AND AppointmentDate = @AppointmentDate\n  AND Status = N'Scheduled';";
        await using var conflictCommand = new SqlCommand(conflictSql, connection);
        conflictCommand.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
        conflictCommand.Parameters.AddWithValue("@AppointmentDate", dto.AppointmentDate);
    
        var conflictCount = (int)await conflictCommand.ExecuteScalarAsync();
    
        if (conflictCount > 0) return CreateAppointmentResult.Conflict;
    
        var insertSql =
            "INSERT INTO dbo.Appointments (IdPatient, IdDoctor, AppointmentDate, Status, Reason)\nVALUES (@IdPatient, @IdDoctor, @AppointmentDate, N'Scheduled', @Reason);";
        await using var insertCommand = new SqlCommand(insertSql, connection);
        insertCommand.Parameters.AddWithValue("@IdPatient", dto.IdPatient);
        insertCommand.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
        insertCommand.Parameters.AddWithValue("@AppointmentDate", dto.AppointmentDate);
        insertCommand.Parameters.AddWithValue("@Reason", dto.Reason);
    
        await insertCommand.ExecuteNonQueryAsync();
    
        return CreateAppointmentResult.Created;
    }
    
    public async Task<UpdateAppointmentResult> UpdateAppointment(int idAppointment, UpdateAppointmentRequestDto dto)
    {
        if (dto.AppointmentDate <= DateTime.Now) return UpdateAppointmentResult.DateInPast;
        
        if (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Length > 250) return UpdateAppointmentResult.InvalidReason;
    
        if (dto.InternalNotes is not null && dto.InternalNotes.Length > 500) return UpdateAppointmentResult.InvalidInternalNotes;
    
        if (dto.Status != "Scheduled" && dto.Status != "Completed" && dto.Status != "Cancelled") return UpdateAppointmentResult.InvalidStatus;
    
        await using var connection = new SqlConnection(_configuration.GetConnectionString("Default"));
        await connection.OpenAsync();
    
        var appointmentSql =
            "SELECT AppointmentDate, Status\nFROM dbo.Appointments\nWHERE IdAppointment = @IdAppointment;";
        await using var appointmentCommand = new SqlCommand(appointmentSql, connection);
        appointmentCommand.Parameters.AddWithValue("@IdAppointment", idAppointment);
    
        await using var reader = await appointmentCommand.ExecuteReaderAsync();
    
        if (!await reader.ReadAsync()) return UpdateAppointmentResult.NotFound;
    
        var currentAppointmentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate"));
        var currentStatus = reader.GetString(reader.GetOrdinal("Status"));
    
        if (currentStatus == "Completed" && currentAppointmentDate != dto.AppointmentDate) return UpdateAppointmentResult.CompletedDateChange;
    
        var patientSql =
            "SELECT IsActive\nFROM dbo.Patients\nWHERE IdPatient = @IdPatient;";
        await using var patientCommand = new SqlCommand(patientSql, connection);
        patientCommand.Parameters.AddWithValue("@IdPatient", dto.IdPatient);
    
        var patientResult = await patientCommand.ExecuteScalarAsync();
    
        if (patientResult == null) return UpdateAppointmentResult.PatientNotFound;
        if (!(bool)patientResult) return UpdateAppointmentResult.PatientInactive;
    
        var doctorSql =
            "SELECT IsActive\nFROM dbo.Doctors\nWHERE IdDoctor = @IdDoctor;";
        await using var doctorCommand = new SqlCommand(doctorSql, connection);
        doctorCommand.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
    
        var doctorResult = await doctorCommand.ExecuteScalarAsync();
    
        if (doctorResult == null) return UpdateAppointmentResult.DoctorNotFound;
        if (!(bool)doctorResult) return UpdateAppointmentResult.DoctorInactive;
    
        if (currentAppointmentDate != dto.AppointmentDate)
        {
            var conflictSql =
                "SELECT COUNT(1)\nFROM dbo.Appointments\nWHERE IdDoctor = @IdDoctor\n  AND AppointmentDate = @AppointmentDate\n  AND IdAppointment <> @IdAppointment\n  AND Status = N'Scheduled';";
            await using var conflictCommand = new SqlCommand(conflictSql, connection);
            conflictCommand.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
            conflictCommand.Parameters.AddWithValue("@AppointmentDate", dto.AppointmentDate);
            conflictCommand.Parameters.AddWithValue("@IdAppointment", idAppointment);
    
            var conflictCount = (int)await conflictCommand.ExecuteScalarAsync();
    
            if (conflictCount > 0) return UpdateAppointmentResult.Conflict;
        }
    
        var updateSql =
            "UPDATE dbo.Appointments\nSET IdPatient = @IdPatient,\n    IdDoctor = @IdDoctor,\n    AppointmentDate = @AppointmentDate,\n    Status = @Status,\n    Reason = @Reason,\n    InternalNotes = @InternalNotes\nWHERE IdAppointment = @IdAppointment;";
        await using var updateCommand = new SqlCommand(updateSql, connection);
        updateCommand.Parameters.AddWithValue("@IdAppointment", idAppointment);
        updateCommand.Parameters.AddWithValue("@IdPatient", dto.IdPatient);
        updateCommand.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
        updateCommand.Parameters.AddWithValue("@AppointmentDate", dto.AppointmentDate);
        updateCommand.Parameters.AddWithValue("@Status", dto.Status);
        updateCommand.Parameters.AddWithValue("@Reason", dto.Reason);
        updateCommand.Parameters.AddWithValue("@InternalNotes", dto.InternalNotes == null ? DBNull.Value : dto.InternalNotes);
    
        await updateCommand.ExecuteNonQueryAsync();
    
        return UpdateAppointmentResult.Updated;
    }
    
    public async Task<DeleteAppointmentResult> DeleteAppointment(int idAppointment)
    {
        await using var connection = new SqlConnection(_configuration.GetConnectionString("Default"));
        await connection.OpenAsync();

        var appointmentSql =
            "SELECT Status\nFROM dbo.Appointments\nWHERE IdAppointment = @IdAppointment;";
        await using var appointmentCommand = new SqlCommand(appointmentSql, connection);
        appointmentCommand.Parameters.AddWithValue("@IdAppointment", idAppointment);

        var statusResult = await appointmentCommand.ExecuteScalarAsync();

        if (statusResult == null) return DeleteAppointmentResult.NotFound;

        var status = (string)statusResult;

        if (status == "Completed") return DeleteAppointmentResult.Conflict;

        var deleteSql =
            "DELETE FROM dbo.Appointments\nWHERE IdAppointment = @IdAppointment;";
        await using var deleteCommand = new SqlCommand(deleteSql, connection);
        deleteCommand.Parameters.AddWithValue("@IdAppointment", idAppointment);

        await deleteCommand.ExecuteNonQueryAsync();

        return DeleteAppointmentResult.Deleted;
    }

}