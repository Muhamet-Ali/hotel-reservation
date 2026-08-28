using System.Globalization;
using System.Security.Cryptography;
using RezervEsnaf.Application.DTOs.Reservations;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Application.Interfaces.Services;

namespace RezervEsnaf.Infrastructure.Services;

public class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IRoomRepository _roomRepository;

    public ReservationService(
        IReservationRepository reservationRepository,
        IRoomRepository roomRepository)
    {
        _reservationRepository = reservationRepository;
        _roomRepository = roomRepository;
    }

    public async Task<IReadOnlyList<MyReservationListDto>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var reservations = await _reservationRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        return reservations
            .Select(reservation => new MyReservationListDto
            {
                Id = reservation.Id,
                ReservationCode = reservation.ReservationCode,
                CheckInDate = reservation.CheckInDate,
                CheckOutDate = reservation.CheckOutDate,
                NightCount = Math.Max(
                    0,
                    (reservation.CheckOutDate.Date - reservation.CheckInDate.Date).Days),
                TotalPrice = reservation.TotalPrice,
                Status = reservation.Status,
                PaymentExpiresAt = reservation.PaymentExpiresAt,
                Rooms = reservation.ReservationRooms
                    .OrderBy(reservationRoom => reservationRoom.Room.RoomNumber)
                    .Select(reservationRoom => new MyReservationRoomDto
                    {
                        RoomName = reservationRoom.Room.Name,
                        RoomNumber = reservationRoom.Room.RoomNumber,
                        RoomTypeName = reservationRoom.Room.RoomType.Name,
                        PricePerNight = reservationRoom.PricePerNight
                    })
                    .ToList()
            })
            .ToList();
    }

    public async Task<ReservationCreatedDto?> CreateAsync(
        string userId,
        CreateReservationDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)
            || request.RoomId <= 0)
        {
            return null;
        }

        var checkInDate = request.CheckInDate.Date;
        var checkOutDate = request.CheckOutDate.Date;

        if (checkInDate < DateTime.Today
            || checkOutDate <= checkInDate
            || request.GuestCount is < 1 or > 10)
        {
            return null;
        }

        var room = await _roomRepository.GetDetailByIdAsync(
            request.RoomId,
            CultureInfo.CurrentUICulture.Name,
            cancellationToken);

        if (room is null || room.NewPrice <= 0)
        {
            return null;
        }

        var reservation =
            await _reservationRepository.CreateIfRoomAvailableAsync(
                userId,
                request.RoomId,
                checkInDate,
                checkOutDate,
                request.GuestCount,
                CreateReservationCode(),
                cancellationToken);

        if (reservation is null)
        {
            return null;
        }

        var reservationRoom = reservation.ReservationRooms.Single();

        return new ReservationCreatedDto
        {
            ReservationId = reservation.Id,
            ReservationCode = reservation.ReservationCode,
            RoomId = request.RoomId,
            RoomName = room.Name,
            CheckInDate = reservation.CheckInDate,
            CheckOutDate = reservation.CheckOutDate,
            NightCount =
                (reservation.CheckOutDate.Date
                 - reservation.CheckInDate.Date).Days,
            PricePerNight = reservationRoom.PricePerNight,
            TotalPrice = reservation.TotalPrice,
            Status = reservation.Status
        };
    }

    public async Task<bool> CancelReservationAsync(
        int reservationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (reservationId <= 0 || string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        return await _reservationRepository.CancelByIdAndUserIdAsync(
            reservationId,
            userId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AdminReservationListDto>> GetAllForAdminAsync(
        AdminReservationFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var reservations = await _reservationRepository.GetAllForAdminAsync(
            filter,
            cancellationToken);

        return reservations
            .Select(reservation => new AdminReservationListDto
            {
                Id = reservation.Id,
                ReservationCode = reservation.ReservationCode,
                CustomerName = $"{reservation.User.FirstName} {reservation.User.LastName}".Trim(),
                CustomerEmail = reservation.User.Email ?? string.Empty,
                CustomerPhoneNumber = reservation.User.PhoneNumber,
                CheckInDate = reservation.CheckInDate,
                CheckOutDate = reservation.CheckOutDate,
                GuestCount = reservation.GuestCount,
                NightCount = Math.Max(
                    0,
                    (reservation.CheckOutDate.Date - reservation.CheckInDate.Date).Days),
                TotalPrice = reservation.TotalPrice,
                Status = reservation.Status,
                CreatedAt = reservation.CreatedAt,
                Rooms = reservation.ReservationRooms
                    .OrderBy(reservationRoom => reservationRoom.Room.RoomNumber)
                    .Select(reservationRoom => new MyReservationRoomDto
                    {
                        RoomName = reservationRoom.Room.Name,
                        RoomNumber = reservationRoom.Room.RoomNumber,
                        RoomTypeName = reservationRoom.Room.RoomType.Name,
                        PricePerNight = reservationRoom.PricePerNight
                    })
                    .ToList()
            })
            .ToList();
    }

    public async Task<bool> CancelReservationForAdminAsync(
        int reservationId,
        CancellationToken cancellationToken = default)
    {
        if (reservationId <= 0)
        {
            return false;
        }

        return await _reservationRepository.CancelByIdForAdminAsync(
            reservationId,
            cancellationToken);
    }

    private static string CreateReservationCode()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(6);
        var randomPart = Convert.ToHexString(randomBytes);

        return $"AUR-{DateTime.UtcNow:yyyyMMdd}-{randomPart}";
    }
}
