using System.Globalization;
using RezervEsnaf.Application.DTOs.RoomTypes;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Application.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Infrastructure.Services;

public class RoomTypeService : IRoomTypeService
{
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly ITranslationService _translationService;
    private readonly ILogger<RoomTypeService> _logger;

    public RoomTypeService(
        IRoomTypeRepository roomTypeRepository,
        ITranslationService translationService,
        ILogger<RoomTypeService> logger)
    {
        _roomTypeRepository = roomTypeRepository;
        _translationService = translationService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RoomTypeListDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var roomTypes = await _roomTypeRepository.GetAllAsync(
            CultureInfo.CurrentUICulture.Name,
            cancellationToken);

        return roomTypes
            .Select(roomType =>
            {
                var translation = roomType.Translations.SingleOrDefault();

                return new RoomTypeListDto
                {
                    Id = roomType.Id,
                    Name = translation?.Name ?? roomType.Name,
                    Description = translation?.Description ?? roomType.Description,
                    ImageName = roomType.ImageName
                };
            })
            .ToList();
    }

    public async Task<RoomTypeOperationResultDto> CreateAsync(
        CreateRoomTypeDto request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var description = request.Description.Trim();
        var imageName = request.ImageName.Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(imageName))
            return Failed("Room type information is missing or invalid.");

        if (await _roomTypeRepository.NameExistsAsync(name, cancellationToken: cancellationToken))
            return Failed("This room type name is already in use.");

        var translations = await TranslateToTurkishAsync(name, description, cancellationToken);
        if (translations is null)
            return Failed("The room type could not be translated. Please try again.");

        var roomType = new RoomType
        {
            Name = name,
            Description = description,
            ImageName = imageName,
            Translations =
            [
                new RoomTypeTranslation
                {
                    CultureCode = "tr-TR",
                    Name = translations[0],
                    Description = translations[1]
                }
            ]
        };

        try
        {
            await _roomTypeRepository.AddAsync(roomType, cancellationToken);
            return new RoomTypeOperationResultDto { Succeeded = true };
        }
        catch (DbUpdateException)
        {
            return Failed("The room type could not be saved.");
        }
    }

    public async Task<UpdateRoomTypeDto?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomTypeRepository.GetByIdForUpdateAsync(id, cancellationToken);
        return roomType is null ? null : new UpdateRoomTypeDto
        {
            Id = roomType.Id,
            Name = roomType.Name,
            Description = roomType.Description,
            ImageName = roomType.ImageName
        };
    }

    public async Task<RoomTypeOperationResultDto> UpdateAsync(
        UpdateRoomTypeDto request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var description = request.Description.Trim();
        var imageName = request.ImageName.Trim();
        var roomType = await _roomTypeRepository.GetByIdForUpdateAsync(request.Id, cancellationToken);

        if (roomType is null)
            return Failed("The room type could not be found.");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(imageName))
            return Failed("Room type information is missing or invalid.");
        if (await _roomTypeRepository.NameExistsAsync(name, request.Id, cancellationToken))
            return Failed("This room type name is already in use.");

        IReadOnlyList<string>? translations = null;
        if (roomType.Name != name || roomType.Description != description)
        {
            translations = await TranslateToTurkishAsync(name, description, cancellationToken);
            if (translations is null)
                return Failed("The room type could not be translated. Please try again.");
        }

        roomType.Name = name;
        roomType.Description = description;
        roomType.ImageName = imageName;
        roomType.UpdatedAt = DateTime.UtcNow;

        if (translations is not null)
        {
            var translation = roomType.Translations.SingleOrDefault(item => item.CultureCode == "tr-TR");
            if (translation is null)
            {
                roomType.Translations.Add(new RoomTypeTranslation
                {
                    CultureCode = "tr-TR",
                    Name = translations[0],
                    Description = translations[1]
                });
            }
            else
            {
                translation.Name = translations[0];
                translation.Description = translations[1];
                translation.UpdatedAt = DateTime.UtcNow;
            }
        }

        try
        {
            await _roomTypeRepository.SaveChangesAsync(cancellationToken);
            return new RoomTypeOperationResultDto { Succeeded = true };
        }
        catch (DbUpdateException)
        {
            return Failed("The room type could not be saved.");
        }
    }

    private async Task<IReadOnlyList<string>?> TranslateToTurkishAsync(
        string name,
        string description,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _translationService.TranslateAsync([name, description], "EN", "TR", cancellationToken);
            return result.Count == 2 ? result : null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError("Room type translation failed. Error type: {ErrorType}", exception.GetType().Name);
            return null;
        }
    }

    private static RoomTypeOperationResultDto Failed(string message) => new() { ErrorMessage = message };
}
