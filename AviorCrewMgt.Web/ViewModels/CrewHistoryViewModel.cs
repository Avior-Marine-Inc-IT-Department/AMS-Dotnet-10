using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Web.ViewModels;

public sealed record CrewHistoryViewModel(IReadOnlyList<ServicePeriod> Periods, IReadOnlyList<JobHistory> Jobs,
    IReadOnlyList<HistoryDocument> Documents);
