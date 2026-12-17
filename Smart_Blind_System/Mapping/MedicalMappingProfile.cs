using AutoMapper;
using BlindSystem.Domain.Entities.MedicalEntities;
using BlindSystem.Domain.Entities.MedicalEntity;
using Smart_Blind_System.API.DTOs.MedicalModuleDtos.MedicalProfileDtos;
using Smart_Blind_System.API.DTOs.MedicalProfileDtos;
using Smart_Blind_System.API.DTOs.MedicalProfileDtos.ChronicDiseaseiesDtos;

namespace Smart_Blind_System.API.Mapping
{
    public class MedicalMappingProfile : Profile
    {
        public MedicalMappingProfile()
        {
            // ===== MedicalProfile =====
            CreateMap<CreateMedicalProfileDto, MedicalProfile>()
                .ForMember(d => d.Notes, o => o.MapFrom(s => s.MedicalNotes))
                .ForMember(d => d.DrPhone, o => o.MapFrom(s => s.DoctorPhone))
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.Medications, o => o.Ignore())
                .ForMember(d => d.Allergies, o => o.Ignore())
                .ForMember(d => d.ChronicDiseases, o => o.Ignore())
                .ForMember(d => d.HistoryEntries, o => o.Ignore());

            CreateMap<UpdateMedicalProfileDto, MedicalProfile>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.Medications, o => o.Ignore())
                .ForMember(d => d.Allergies, o => o.Ignore())
                .ForMember(d => d.ChronicDiseases, o => o.Ignore())
                .ForMember(d => d.HistoryEntries, o => o.Ignore());

            CreateMap<MedicalProfile, MedicalProfileDto>()
                .ForMember(d => d.MedicalNotes, o => o.MapFrom(s => s.Notes))
                .ForMember(d => d.DoctorPhone, o => o.MapFrom(s => s.DrPhone))
                .ForMember(d => d.BloodType, o => o.MapFrom(s => s.BloodType.ToString()))
                .ForMember(d => d.MedicalHistory, o => o.MapFrom(s => s.HistoryEntries));

            // ===== Allergy =====
            CreateMap<CreateAllergyDto, Allergy>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<UpdateAllergyDto, Allergy>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<Allergy, AllergyDto>();

            // ===== ChronicDisease =====
            CreateMap<CreateChronicDiseaseDto, ChronicDisease>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<UpdateChronicDiseaseDto, ChronicDisease>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<ChronicDisease, ChronicDiseaseDto>();

            // ===== MedicalHistoryEntry =====
            CreateMap<CreateMedicalHistoryEntryDto, MedicalHistoryEntry>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<UpdateMedicalHistoryEntryDto, MedicalHistoryEntry>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<MedicalHistoryEntry, MedicalHistoryEntryDto>();

            // ===== Medication =====
            CreateMap<CreateMedicationDto, Medication>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<UpdateMedicationDto, Medication>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.Ignore())
                .ForMember(d => d.MedicalProfileId, o => o.Ignore())
                .ForMember(d => d.MedicalProfile, o => o.Ignore());
            CreateMap<Medication, MedicationDto>();
        }
    }
}