using System;
using System.Threading;
using Mahyar.Application.Common;
using Mahyar.Application.Reading;
using Mahyar.Application.Reading.Uc25ViewReadingProgress;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Tests.Reading
{
    public class Uc25ViewReadingProgressHandlerTests
    {
        private static readonly Guid UserGuid = new("22222222-2222-2222-2222-222222222222");
        private static readonly Guid PlanGuid = new("44444444-4444-4444-4444-444444444444");

        private readonly FakeReadingProgressQueries _queries = new();
        private readonly Uc25ViewReadingProgressHandler _handler;

        public Uc25ViewReadingProgressHandlerTests()
        {
            _handler = new Uc25ViewReadingProgressHandler(_queries);
        }

        private static ReadingProgressDto SampleProgress() =>
            new(
                new[]
                {
                    new PlanProgressDto(
                        PlanGuid, "Active", 42.86, 1, 3, 1, 1, 1, 7,
                        new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10)),
                },
                2);

        [Fact]
        public async Task Returns_the_progress_read_model_from_the_port()
        {
            var expected = SampleProgress();
            _queries.Result = expected;

            var result = await _handler.HandleAsync(new Uc25ViewReadingProgressQuery(UserGuid, PlanGuid), CancellationToken.None);

            Assert.Same(expected, result);
            Assert.Equal(UserId.From(UserGuid), _queries.LastUserId);
            Assert.Equal(ReadingPlanId.From(PlanGuid), _queries.LastPlanId);
        }

        [Fact]
        public async Task Without_a_plan_id_passes_null_to_the_port()
        {
            _queries.Result = SampleProgress();

            await _handler.HandleAsync(new Uc25ViewReadingProgressQuery(UserGuid, null), CancellationToken.None);

            Assert.Null(_queries.LastPlanId);
        }

        [Fact]
        public async Task Plan_not_found_for_this_user_throws_NotFoundException_with_plan_not_found()
        {
            _queries.Result = null;

            var ex = await Assert.ThrowsAsync<NotFoundException>(
                () => _handler.HandleAsync(new Uc25ViewReadingProgressQuery(UserGuid, PlanGuid), CancellationToken.None));

            Assert.Equal("reading.plan_not_found", ex.Code);
            Assert.Equal("The reading plan was not found.", ex.Message);
        }
    }
}
