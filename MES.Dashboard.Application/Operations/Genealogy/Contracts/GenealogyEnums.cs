namespace MES.Dashboard.Application.Operations.Genealogy.Contracts;

public enum GenealogySearchType
{
    LotId = 0,
    WaferId = 1,
    BoxId = 2
}

public enum GenealogyRelationshipSource
{
    Direct = 0,
    History = 1,
    Inferred = 2
}

public enum GenealogyEventType
{
    Root = 0,
    Split = 1,
    Combine = 2,
    Merge = 3,
    Rework = 4,
    Adapt = 5,
    Loss = 6,
    Pack = 7,
    Link = 8,
    PnpLink = 9,
    Inferred = 10,
    Unknown = 11
}

public enum GenealogyWarningCode
{
    None = 0,
    LotNotFound = 1,
    WaferNotFound = 2,
    BoxNotFound = 3,
    GenealogyIncomplete = 4,
    RelationshipInferred = 5,
    ReworkBranchDetected = 6,
    RepeatedLotIdDetected = 7,
    PossibleLotIdReuseDetected = 8
}
