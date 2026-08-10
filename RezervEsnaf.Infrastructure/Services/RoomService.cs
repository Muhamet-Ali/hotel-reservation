using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RezervEsnaf.Application.DTOs.Rooms;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Infrastructure.Services;

public class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepository;
    private readonly ITranslationService _translationService;
    private readonly ILogger<RoomService> _logger;

    public RoomService(
        IRoomRepository roomRepository,
        ITranslationService translationService,
        ILogger<RoomService> logger)
    {
        _roomRepository = roomRepository;
        _translationService = translationService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AdminRoomListDto>> GetAllForAdminAsync(
        CancellationToken cancellationToken = default)
    {
        var rooms = await _roomRepository.GetAllForAdminAsync(cancellationToken);

        return rooms
            .Select(room => new AdminRoomListDto
            {
                Id = room.Id,
                RoomNumber = room.RoomNumber,
                Name = room.Name,
                RoomTypeName = room.RoomType.Name,
                BedCount = room.BedCount,
                OldPrice = room.OldPrice,
                NewPrice = room.NewPrice,
                CreatedAt = room.CreatedAt
            })
            .ToList();
    }

    public async Task<CreateRoomResultDto> CreateAsync(
        CreateRoomDto request,
        CancellationToken cancellationToken = default)
    {
        var roomNumber = request.RoomNumber.Trim();
        var name = request.Name.Trim();
        var description = request.Description.Trim();

        if (string.IsNullOrWhiteSpace(roomNumber)
            || string.IsNullOrWhiteSpace(name)
            || string.IsNullOrWhiteSpace(description))
        {
            return Failed("Room information is missing or invalid.");
        }

        if (request.ImageNames.Count != 3)
        {
            return Failed("Exactly 3 images are required for a room.");
        }

        if (request.BedCount < 1 || request.NewPrice <= 0)
        {
            return Failed("Bed count and current price must be valid.");
        }

        if (request.OldPrice.HasValue && request.OldPrice.Value < request.NewPrice)
        {
            return Failed("Old price cannot be lower than the current price.");
        }

        if (!await _roomRepository.RoomTypeExistsAsync(request.RoomTypeId, cancellationToken))
        {
            return Failed("The selected room type could not be found.");
        }

        if (await _roomRepository.RoomNumberExistsAsync(roomNumber, cancellationToken))
        {
            return Failed("This room number is already in use.");
        }

        var translations = await TranslateToTurkishAsync(name, description, cancellationToken);

        if (translations is null)
        {
            return Failed("The room could not be translated. Please try again.");
        }

        var room = new Room
        {
            RoomNumber = roomNumber,
            Name = name,
            Description = description,
            BedCount = request.BedCount,
            OldPrice = request.OldPrice,
            NewPrice = request.NewPrice,
            RoomTypeId = request.RoomTypeId,
            Translations =
            [
                new RoomTranslation
                {
                    CultureCode = "tr-TR",
                    Name = translations[0],
                    Description = translations[1]
                }
            ],
            Images = request.ImageNames
                .Select(imageName => new RoomImage { ImageName = imageName })
                .ToList()
        };

        try
        {
            await _roomRepository.AddAsync(room, cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Failed("This room number was used by another operation.");
        }

        return new CreateRoomResultDto
        {
            Succeeded = true,
            RoomId = room.Id
        };
    }

    public async Task<UpdateRoomDto?> GetForUpdateAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        if (roomId <= 0)
        {
            return null;
        }

        var room = await _roomRepository.GetByIdForUpdateAsync(roomId, cancellationToken);

        if (room is null)
        {
            return null;
        }

        return new UpdateRoomDto
        {
            Id = room.Id,
            RoomNumber = room.RoomNumber,
            Name = room.Name,
            Description = room.Description,
            BedCount = room.BedCount,
            OldPrice = room.OldPrice,
            NewPrice = room.NewPrice,
            RoomTypeId = room.RoomTypeId,
            Images = room.Images
                .OrderBy(image => image.Id)
                .Select(image => new UpdateRoomImageDto
                {
                    Id = image.Id,
                    ImageName = image.ImageName
                })
                .ToList()
        };
    }

    public async Task<UpdateRoomResultDto> UpdateAsync(
        UpdateRoomDto request,
        CancellationToken cancellationToken = default)
    {
        var roomNumber = request.RoomNumber.Trim();
        var name = request.Name.Trim();
        var description = request.Description.Trim();

        if (request.Id <= 0
            || string.IsNullOrWhiteSpace(roomNumber)
            || string.IsNullOrWhiteSpace(name)
            || string.IsNullOrWhiteSpace(description))
        {
            return UpdateFailed("Room information is missing or invalid.");
        }

        if (request.BedCount is < 1 or > 20 || request.NewPrice <= 0)
        {
            return UpdateFailed("Bed count and current price must be valid.");
        }

        if (request.OldPrice.HasValue && request.OldPrice.Value < request.NewPrice)
        {
            return UpdateFailed("Old price cannot be lower than the current price.");
        }

        if (!await _roomRepository.RoomTypeExistsAsync(request.RoomTypeId, cancellationToken))
        {
            return UpdateFailed("The selected room type could not be found.");
        }

        var room = await _roomRepository.GetByIdForUpdateAsync(request.Id, cancellationToken);

        if (room is null)
        {
            return UpdateFailed("The room to update could not be found.");
        }

        if (room.Images.Count != 3)
        {
            return UpdateFailed("The room image records are missing or invalid.");
        }

        if (await _roomRepository.RoomNumberExistsForAnotherRoomAsync(
                roomNumber,
                request.Id,
                cancellationToken))
        {
            return UpdateFailed("This room number is used by another room.");
        }

        var translatableContentChanged = room.Name != name || room.Description != description;
        IReadOnlyList<string>? translations = null;

        if (translatableContentChanged)
        {
            translations = await TranslateToTurkishAsync(name, description, cancellationToken);

            if (translations is null)
            {
                return UpdateFailed("The room could not be translated. Please try again.");
            }
        }

        var replacedImageNames = new List<string>();

        foreach (var requestedImage in request.Images.Where(image => image.NewImageName is not null))
        {
            var roomImage = room.Images.SingleOrDefault(image => image.Id == requestedImage.Id);

            if (roomImage is null)
            {
                return UpdateFailed("The image record to update could not be found.");
            }

            replacedImageNames.Add(roomImage.ImageName);
            roomImage.ImageName = requestedImage.NewImageName!;
        }

        room.RoomNumber = roomNumber;
        room.Name = name;
        room.Description = description;
        room.BedCount = request.BedCount;
        room.OldPrice = request.OldPrice;
        room.NewPrice = request.NewPrice;
        room.RoomTypeId = request.RoomTypeId;

        if (translations is not null)
        {
            var translation = room.Translations.SingleOrDefault(
                item => item.CultureCode == "tr-TR");

            if (translation is null)
            {
                room.Translations.Add(new RoomTranslation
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
            await _roomRepository.UpdateAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return UpdateFailed("This room number was used by another operation.");
        }
        catch (DbUpdateException)
        {
            return UpdateFailed("A database error occurred while updating the room.");
        }

        return new UpdateRoomResultDto
        {
            Succeeded = true,
            ReplacedImageNames = replacedImageNames
        };
    }

    private static CreateRoomResultDto Failed(string message)
    {
        return new CreateRoomResultDto { ErrorMessage = message };
    }

    private static UpdateRoomResultDto UpdateFailed(string message)
    {
        return new UpdateRoomResultDto { ErrorMessage = message };
    }

    private async Task<IReadOnlyList<string>?> TranslateToTurkishAsync(
        string name,
        string description,
        CancellationToken cancellationToken)
    {
        try
        {
            var translatedTexts = await _translationService.TranslateAsync(
                [name, description],
                "EN",
                "TR",
                cancellationToken);

            return translatedTexts.Count == 2 ? translatedTexts : null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(
                "Room translation failed. Error type: {ErrorType}",
                exception.GetType().Name);
            return null;
        }
    }

    public async Task<DeleteRoomDto?> GetForDeleteAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        if (roomId <= 0)
        {
            return null;
        }

        var room = await _roomRepository.GetByIdForDeleteAsync(roomId, cancellationToken);

        if (room is null)
        {
            return null;
        }

        return new DeleteRoomDto
        {
            Id = room.Id,
            RoomNumber = room.RoomNumber,
            Name = room.Name,
            RoomTypeName = room.RoomType.Name,
            ImageNames = room.Images
                .OrderBy(image => image.Id)
                .Select(image => image.ImageName)
                .ToList()
        };
    }

    public async Task<DeleteRoomResultDto> DeleteAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        if (roomId <= 0)
        {
            return DeleteFailed("A valid room was not selected.");
        }

        var room = await _roomRepository.GetByIdForDeleteAsync(roomId, cancellationToken);

        if (room is null)
        {
            return DeleteFailed("The room could not be found.");
        }

        if (await _roomRepository.HasReservationsAsync(roomId, cancellationToken))
        {
            return DeleteFailed("This room cannot be deleted because it has reservation history.");
        }

        var imageNames = room.Images.Select(image => image.ImageName).ToList();

        try
        {
            await _roomRepository.DeleteAsync(room, cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 547 })
        {
            return DeleteFailed("This room cannot be deleted because it is used by another record.");
        }
        catch (DbUpdateException)
        {
            return DeleteFailed("A database error occurred while deleting the room.");
        }

        return new DeleteRoomResultDto
        {
            Succeeded = true,
            DeletedImageNames = imageNames
        };
    }

    private static DeleteRoomResultDto DeleteFailed(string message)
    {
        return new DeleteRoomResultDto { ErrorMessage = message };
    }

    public async Task<RoomsByTypeDto?> GetByRoomTypeIdAsync(
        int roomTypeId,
        DateTime checkInDate,
        DateTime checkOutDate,
        CancellationToken cancellationToken = default)
    {
        var roomType = await _roomRepository.GetByRoomTypeIdAsync(
            roomTypeId,
            checkInDate,
            checkOutDate,
            CultureInfo.CurrentUICulture.Name,
            cancellationToken);

        if (roomType is null)
        {
            return null;
        }

        var roomTypeName = roomType.Translations.SingleOrDefault()?.Name
            ?? roomType.Name;

        return new RoomsByTypeDto
        {
            RoomTypeId = roomType.Id,
            RoomTypeName = roomTypeName,
            Rooms = roomType.Rooms
                .OrderBy(room => room.RoomNumber)
                .Select(room => MapRoom(room, roomTypeName))
                .ToList()
        };
    }



    public async Task<RoomsByTypeDto> GetAvailableAsync(
        DateTime checkInDate,
        DateTime checkOutDate,
        CancellationToken cancellationToken = default)
    {
        var rooms = await _roomRepository.GetAvailableAsync(
            checkInDate,
            checkOutDate,
            CultureInfo.CurrentUICulture.Name,
            cancellationToken);

        return new RoomsByTypeDto
        {
            RoomTypeName = "All Available",
            Rooms = rooms
                .Select(room => MapRoom(
                    room,
                    room.RoomType.Translations.SingleOrDefault()?.Name
                        ?? room.RoomType.Name))
                .ToList()
        };
    }

    public async Task<RoomDetailDto?> GetDetailByIdAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        if (roomId <= 0)
        {
            return null;
        }

        var room = await _roomRepository.GetDetailByIdAsync(
            roomId,
            CultureInfo.CurrentUICulture.Name,
            cancellationToken);

        if (room is null)
        {
            return null;
        }

        var translation = room.Translations.SingleOrDefault();
        var roomTypeTranslation = room.RoomType.Translations.SingleOrDefault();

        return new RoomDetailDto
        {
            Id = room.Id,
            Name = translation?.Name ?? room.Name,
            RoomNumber = room.RoomNumber,
            Description = translation?.Description ?? room.Description,
            BedCount = room.BedCount,
            RoomTypeId = room.RoomTypeId,
            RoomTypeName = roomTypeTranslation?.Name ?? room.RoomType.Name,
            OldPrice = room.OldPrice,
            NewPrice = room.NewPrice,
            Images = room.Images
                .OrderBy(image => image.Id)
                .Select(image => new RoomImageDto
                {
                    Id = image.Id,
                    ImageName = image.ImageName
                })
                .ToList()
        };
    }

    private static RoomListDto 
        MapRoom( RezervEsnaf.Domain.Entities.Room room, string roomTypeName)
    {
        var translation = room.Translations.SingleOrDefault();

        return new RoomListDto
        {
            Id = room.Id,
            Name = translation?.Name ?? room.Name,
            RoomNumber = room.RoomNumber,
            RoomTypeName = roomTypeName,
            Description = translation?.Description ?? room.Description,
            BedCount = room.BedCount,
            OldPrice = room.OldPrice,
            NewPrice = room.NewPrice,
            ImageName = room.Images
                .OrderBy(image => image.Id)
                .Select(image => image.ImageName)
                .FirstOrDefault()
        };
    }
}
