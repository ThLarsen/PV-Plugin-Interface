using System.Collections.Generic;

namespace SNNF.BQ.Plugins.Scoring;

public class ScoringPluginResult
{
    public string Decision { get; set; }
    public string Score { get; set; }
    public string Rating { get; set; }

    public string PayRemarks1 { get; set; }
    public string PayRemarks2 { get; set; }
    public string PayRemarks3 { get; set; }

    public string RealEstate { get; set; }
    public string Business1 { get; set; }
    public string Business2 { get; set; }
    public string Business3 { get; set; }
    public string ExtraId { get; set; }
    public string CompanyType { get; set; }
    public string DateInBr { get; set; }
    public string Leader { get; set; }
    public string Nace { get; set; }
    public string NaceLabel { get; set; }
    public string Notes { get; set; }

    public CustomerInfo NewCustomer { get; set; } = new();
    public AddressInfo NewAddress { get; set; } = new();
    public PrivateCompanyOwnerInfo NewPrivateCompanyOwner { get; set; } = new();

    public bool UpdatePartClassifications { get; set; }
    public bool UpdatePartVars { get; set; }

    public string PartRelations { get; set; }
    public string KYCList { get; set; }
    public string DuplicateHitList { get; set; }
    public string DebtRegisterList { get; set; }
    public string ActivityList { get; set; }
    public string PayoutList { get; set; }
    public string CaseDocumentList { get; set; }
    public string SplitCaseInfo { get; set; }
    public string CaseVariableList { get; set; }
    public string CustomerUpdateList { get; set; }
    public string RawAddressList { get; set; }
    public string DebtInsuranceUpdateList { get; set; }
    public string AuthorizationList { get; set; }
    public string Signatories { get; set; }
    public string PartSignatories { get; set; }

    public string BlackListNotes { get; set; }
    public string ExternalSystemRef { get; set; }
    public string ExternalRef2 { get; set; }

    public int CreditReportSequence { get; set; }

    public List<FinancialKeyInfo> FinancialKeyInfoList { get; set; } = new();
}

public class CustomerInfo
{
    public string LastName { get; set; }
    public string FirstName { get; set; }
    public string NewOrgPerNO { get; set; }
    public string NewExternalRef { get; set; }
    public string Sex { get; set; }
    public string SubsidiaryNo { get; set; }
    public string Sector { get; set; }
    public string Nace { get; set; }
    public string VatRegNo { get; set; }
    public string NoAds { get; set; }
    public string CountryCode { get; set; }
    public string LangCharCode { get; set; }
    public string Language { get; set; }
    public string Confidential { get; set; }
    public string CustomerState { get; set; }

    public string PartVars { get; set; }
    public string PartCreateAddressList { get; set; }
}

public class AddressInfo
{
    public string Address1 { get; set; }
    public string Address2 { get; set; }
    public string Address3 { get; set; }
    public string Zip { get; set; }
    public string City { get; set; }
    public string County { get; set; }
    public string Country { get; set; }
    public string CountryCharCode { get; set; }
    public string Name { get; set; }
    public string EMail { get; set; }
    public string Phone { get; set; }
    public string Mobile { get; set; }
    public string Fax { get; set; }
}

public class PrivateCompanyOwnerInfo
{
    public string LastName { get; set; }
    public string FirstName { get; set; }
    public string OrgPerNr { get; set; }
    public string SearchExternalReference { get; set; }
}

public class FinancialKeyInfo
{
    public int CreditReportSequence { get; set; }
    public string Year { get; set; }
    public string TaxClass { get; set; }
    public int Employees { get; set; }

    public decimal Capital { get; set; }
    public decimal CapitalTotal { get; set; }
    public decimal CashBank { get; set; }
    public decimal CostFinancialGross { get; set; }
    public decimal CostFinancialNet { get; set; }
    public decimal EquityLiability { get; set; }
    public decimal LongTermDebt { get; set; }
    public decimal NetResult { get; set; }
    public decimal PropertyImmaterial { get; set; }
    public decimal Result { get; set; }
    public decimal ShareCapital { get; set; }
    public decimal StockCost { get; set; }
    public decimal StockValue { get; set; }
    public decimal TotalAsset { get; set; }
    public decimal TotalDebt { get; set; }
    public decimal Turnover { get; set; }
    public decimal AccountReceivables { get; set; }
    public decimal LoanCapital { get; set; }
    public decimal CashFlow { get; set; }
    public decimal LossBuffer { get; set; }
    public decimal OperCost { get; set; }
    public decimal ResultYear { get; set; }
    public decimal PropOper { get; set; }
    public decimal PropFin { get; set; }
    public decimal PropTot { get; set; }
    public decimal ShortTermDebt { get; set; }
    public decimal ResultOrd { get; set; }
    public decimal Assets { get; set; }
    public decimal Allocations { get; set; }
    public decimal IncomeFinancialGross { get; set; }
    public decimal Depreciation { get; set; }
    public decimal IncomeOther { get; set; }

    public decimal CapitalRentabilityTotal { get; set; }
    public decimal PctCapital { get; set; }
    public decimal PctLiquid { get; set; }
    public decimal PctLiquid2 { get; set; }
    public decimal PctLiquid3 { get; set; }
    public decimal RateCoverage { get; set; }
    public decimal ResultGrade { get; set; }
    public decimal CapRntbtyOwn { get; set; }
}
