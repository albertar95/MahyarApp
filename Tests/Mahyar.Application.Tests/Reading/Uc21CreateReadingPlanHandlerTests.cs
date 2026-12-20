using System;
using System.Collections.Generic;
using System.Threading;
using Mahyar.Application.Common;
using Mahyar.Application.Reading;
using Mahyar.Application.Reading.Uc21CreateReadingPlan;
using Mahyar.Application.Tests.Fakes;
using Mahyar.Domain.Reading.Events;
using Mahyar.Domain.Reading.Services;

namespace Mahyar.Application.Tests.Reading
{
    public class Uc21CreateReadingPlanHandlerTests
    {
        private static readonly Guid UserGuid = new("22222222-2222-2222-2222-222222222222");

        private readonly List<string> _calls = new List<string>();
        private readonly FakeReadingPlanRepository _plans;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly Uc21CreateReadingPlanHandler _handler;
        private readonly Mahyar.Application.Tests.QuranContent.FakeQuranReadQueries _quran = new()
        {
            Surahs = new[] { Mahyar.Application.Tests.QuranContent.FakeQuranReadQueries.CreateSurahSummary(1, 7) },
        };

        public Uc21CreateReadingPlanHandlerTests()
        {
            _plans = new FakeReadingPlanRepository(_calls);
            _unitOfWork = new FakeUnitOfWork(_calls);
            var scheduleService = new ReadingScheduleService(new FakeQuranStructure());
            _handler = new Uc21CreateReadingPlanHandler(_plans, _unitOfWork, scheduleService, _quran);
        }

        /// <summary>Surah 1 verses 1 to 7, daily, from 2026-01-01 to 2026-01-03.</summary>
        private static Uc21CreateReadingPlanCommand ValidCommand() =>
            new(UserGuid, 1, 1, 1, 7, "daily", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 3));

        [Fact]
        public async Task Happy_path_returns_three_daily_slots_in_quran_order()
        {
            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            var expected = new[]
            {
                new ScheduledReadingDto(new DateOnly(2026, 1, 1), 1, 1, 1, 3),
                new ScheduledReadingDto(new DateOnly(2026, 1, 2), 1, 4, 1, 5),
                new ScheduledReadingDto(new DateOnly(2026, 1, 3), 1, 6, 1, 7),
            };
            Assert.Equal(expected, result.Schedule);
        }

        [Fact]
        public async Task Happy_path_adds_the_plan_and_saves_once()
        {
            var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            Assert.Equal(new[] { "Add", "SaveChanges" }, _calls);

            var plan = Assert.Single(_plans.Added);
            Assert.Equal(result.PlanId, plan.Id.Value);
            Assert.Equal(UserGuid, plan.UserId.Value);
        }

        [Fact]
        public async Task Happy_path_raises_ReadingPlanCreated()
        {
            await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

            var plan = Assert.Single(_plans.Added);
            var evt = Assert.IsType<ReadingPlanCreated>(Assert.Single(plan.DomainEvents));
            Assert.Equal(plan.Id, evt.ReadingPlanId);
            Assert.Equal(plan.UserId, evt.UserId);
        }

        [Fact]
        public async Task Before_the_quran_text_is_imported_the_error_says_so_and_nothing_is_saved()
        {
            _quran.Surahs = Array.Empty<Mahyar.Application.QuranContent.SurahSummaryDto>();

            var ex = await Assert.ThrowsAsync<ConflictException>(
                () => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

            Assert.Equal("content.quran_not_imported", ex.Code);
            Assert.Empty(_plans.Added);
        }

        [Fact]
        public async Task Invalid_frequency_throws_ValidationException_and_saves_nothing()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => _handler.HandleAsync(ValidCommand() with { Frequency = "monthly" }, CancellationToken.None));

            Assert.Equal("reading.invalid_frequency", ex.Code);
            Assert.Equal("The reading frequency is not valid.", ex.Message);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Custom_frequency_throws_NotSupportedException_and_saves_nothing()
        {
            await Assert.ThrowsAsync<NotSupportedException>(
                () => _handler.HandleAsync(ValidCommand() with { Frequency = "custom" }, CancellationToken.None));

            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Range_whose_end_comes_before_its_start_throws_ArgumentException_and_saves_nothing()
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(ValidCommand() with { FromVerse = 7, ToVerse = 1 }, CancellationToken.None));

            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Verse_beyond_the_end_of_the_surah_throws_ArgumentException_and_saves_nothing()
        {
            // Surah 1 has 7 verses, so verse 8 is not a valid Quranic range.
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(ValidCommand() with { ToVerse = 8 }, CancellationToken.None));

            Assert.Empty(_calls);
        }
    }
}
