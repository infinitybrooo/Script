using System;

namespace InfinityScript.MaintenanceQa;

internal sealed record Journey(Guid ProjectId, Guid DocumentId, Guid FirstBlock, Guid SecondBlock);
