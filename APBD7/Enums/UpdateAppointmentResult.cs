namespace APBD7.Enums;

public enum UpdateAppointmentResult
{
    Updated,
    NotFound,
    PatientNotFound,
    PatientInactive,
    DoctorNotFound,
    DoctorInactive,
    DateInPast,
    InvalidReason,
    InvalidInternalNotes,
    InvalidStatus,
    CompletedDateChange,
    Conflict
}