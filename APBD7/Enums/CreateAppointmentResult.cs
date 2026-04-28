namespace APBD7.Enums;

public enum CreateAppointmentResult
{
    Created,
    PatientNotFound,
    PatientInactive,
    DoctorNotFound,
    DoctorInactive,
    DateInPast,
    InvalidReason,
    Conflict
}