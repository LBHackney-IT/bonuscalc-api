using System;

namespace BonusCalcApi.V1.Boundary.Response
{
    public class FailedWorkOrderEventResponse
    {
        public int Id { get; set; }

        public string WorkOrderId { get; set; }

        public string OperativeId { get; set; }

        public string FailureReason { get; set; }

        public string ErrorMessage { get; set; }

        public DateTime? ClosedAt { get; set; }

        public Guid EventId { get; set; }

        public DateTime EventTime { get; set; }

        public string SqsMessageId { get; set; }

        public string Status { get; set; }

        public int AttemptCount { get; set; }

        public DateTime FirstFailedAt { get; set; }

        public DateTime LastFailedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public string ResolvedBy { get; set; }
    }
}
