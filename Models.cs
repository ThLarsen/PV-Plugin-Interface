using System;
using System.Collections.Generic;

namespace SNNF.BQ.Plugins.Scoring.Models;

public class PlugRelationListNode {														
    public string FirstName { get; set; }												
    public string LastName { get; set; }												
    public string OrgPerNr { get; set; }												
    public int? V21Customer { get; set; }												
    public DateTime? BirthDate { get; set; }												
    public bool Validated { get; set; }												
    public string UsageName { get; set; }												
    public string RelationTypeName { get; set; }												
														
    public bool? DeleteExistingOfSameType { get; set; }												
														
    public List<PlugRelationDetailListNode> Details { get; set; } = new();														
}														
public class PlugPartSignatory {														
    public string PerNo { get; set; }												
    public string Name { get; set; }												
    public string AuthLevel { get; set; }												
    public bool? Automatic { get; set; }												
    public string LastName { get; set; }												
    public string FirstName { get; set; }												
    public string RoleName { get; set; }												
    public string Info { get; set; }												
    public int? UsedWhen { get; set; }												
    public string EMail { get; set; }												
    public string Phone { get; set; }												
    public int? User { get; set; }												
    public string AuthorizationCode { get; set; }												
    public string AuthorizationName { get; set; }												
    public int? Group { get; set; }												
    public string RoleCode { get; set; }												
    public DateTime? BirthDate { get; set; }												
    public bool? Mandatory { get; set; }												
    public qPartSignatory.TypeEnum? Type { get; set; }												
}														
public class PlugRelationDetailListNode {														
    public string DetailTypeName { get; set; }												
    public int? DetailTypeCode { get; set; }												
    public string UsageName { get; set; }												
														
    /// <summary>														
    /// Should contain the value of the detail as a string, no matter what type of data														
    /// </summary>														
    public string ValueText { get; set; }												
}														
public class PlugProduct {														
    public enum CategoryEnum {														
        None = 1,														
        Deposit = 2,														
        Loan = 3,														
        Profit = 4,														
        Loss = 5,														
        Active = 6,														
        Passive = 7,														
        Cash = 8,														
        Leasing = 9,														
        OffBalanceProduct = 10														
    }														
    public CategoryEnum? Category { get; set; }												
    public int? Sequence { get; set; }												
    public string Name { get; set; }												
    public int? Code { get; set; }												
}														
public class PlugAgreement {														
    public int? Sequence { get; set; }												
    public string Name { get; set; }												
    public string ExternalTitle { get; set; }												
    public int? Code { get; set; }												
    public int? ContractType { get; set; }												
    public PlugProduct Product { get; set; }												
    public int? PurposeCode { get; set; }												
    public decimal? DownPaymentPctMax { get; set; }												
    public decimal? DownPaymentPctMin { get; set; }												
    public decimal? DownPaymentPctDefault { get; set; }												
    public int? DownPaymentPercentageBaseAmountType { get; set; }												
    public int? ResidualValuePercentageBaseAmountType { get; set; }												
}														
public class PlugCasePrint {														
    public bool? IsCancelled { get; set; }												
    public bool? IsUploaded { get; set; }												
    public bool? IsReceived { get; set; }												
    public DateTime? GeneratedDate { get; set; }												
    public DateTime? ReceivedDate { get; set; }												
    public bool? Archived { get; set; }												
    public string ExtName { get; set; }												
    public string ExtUrl { get; set; }												
    public string ArchiveId { get; set; }												
    public List<PlugDocProd> Documents { get; set; } = new();												
    public List<PlugDocumentSigner> Signers { get; set; } = new();												
}														
public class PlugSalesperson {														
    public string Seller { get; set; }												
    public int? SellerNo { get; set; }												
    public string CellPhone { get; set; }												
    public string EMail { get; set; }												
    public string AgentNo { get; set; }												
    public string ExternalRef { get; set; }												
}														
public class PlugDocProd {														
    public int? Code { get; set; }												
    public string Type { get; set; }												
    public string Text { get; set; }												
}														
public class PlugDocumentSigner {														
    public string SSN { get; set; }												
    public string FirstName { get; set; }												
    public string LastName { get; set; }												
    public string SignedBy { get; set; }												
    public string ArchiveId { get; set; }												
}														
public class PlugCustomer {														
    public enum PlugType {														
         Company = 1,														
         Private = 2,														
         Government = 3														
    }														
														
    public string FirstName { get; set; }												
    public string LastName { get; set; }												
    public string OrgPerNr { get; set; }												
    public int? V21Customer { get; set; }												
    public DateTime? BirthDate { get; set; }												
    public string CreditAccount { get; set; }												
    public string Employer { get; set; }												
    public int? Type { get; set; }												
    public string SectorLabel { get; set; }												
    public string ActivityLabel { get; set; }												
    public string VatRegNo { get; set; }												
    public string PassportInfo { get; set; }												
    public string ExternalRef { get; set; }												
    public string Sex { get; set; }												
														
    public List<PlugAddress> AddressList { get; set; } = new();
    public List<PlugPartDetail> PartDetailList { get; set; } = new();
}														
public class PlugAddress {														
    public int Sequence { get; set; }												
    public string Name { get; set; }												
    public string Address1 { get; set; }												
    public string Address2 { get; set; }												
    public string Address3 { get; set; }												
    public string City { get; set; }												
    public string Zip { get; set; }												
    public string Country { get; set; }												
    public string CountryCharCode { get; set; }												
    public int? LocationCode { get; set; }												
    public string County { get; set; }												
    public string Phone { get; set; }												
    public string Fax { get; set; }												
    public string Mobile { get; set; }												
    public string EMail { get; set; }												
    public string EInvoice { get; set; }												
														
    // help properties														
    public string TypeName { get; set; }												
    public string TypeUsageName { get; set; }												
}														
public class PlugAuthorizationListNode {														
    public int Type { get; set; }												
    public string Code { get; set; }												
    public string Name { get; set; }												
}														
public class PlugKYCListNode {														
    public int? TypeCode { get; set; }												
    public int? StatusUsage { get; set; }												
    public int? Value { get; set; }												
    public bool? DoNotOverideManual { get; set; }												
    public string ExternalRef { get; set; }												
    public string Note { get; set; }												
    public int? ClassificationCode { get; set; }												
}														
public class PlugPartDetail {														
    public enum DataTypeList : int {														
        StringTextbox = 0,														
        IntTextbox = 1,														
        DecimalTextbox = 2,														
        MoneyTextbox = 3,														
        DateTextbox = 4,														
        Checkbox = 5,														
        DropDownList = 6														
    }														
    public DataTypeList? TypeDataType { get; set; }												
    public int? TypeCode { get; set; }												
    public string TypeName { get; set; }												
    public string Text { get; set; }												
    public int? IntData { get; set; }												
    public decimal? DecimalData { get; set; }												
    public decimal? MoneyData { get; set; }												
    public DateTime? DateData { get; set; }												
    public bool BoolData { get; set; }												
}														
public class PlugActivityListNode {														
    public enum OPList {														
        Check = 0,														
        Uncheck = 1,														
        Reset = 2,														
        Remove = 3														
    }														
    public int? Code { get; set; }												
    public OPList? Operation { get; set; }												
}														
public class PlugCustomerUpdate {														
    public int? Sequence { get; set; }      // mandatory in version 1												
    public bool? UpdateCustomerRow { get; set; } // set to true if PV should update field like LastName, FirstName,...												
    public string FirstName { get; set; }												
    public string LastName { get; set; }												
    public string OrgPerNr { get; set; }												
    public DateTime? BirthDate { get; set; }												
    public string CreditAccount { get; set; }												
    public string SectorLabel { get; set; }												
    public string ActivityLabel { get; set; }												
														
    public List<PlugAddressUpdate> AddressList { get; set; } = new(); // only given when one wants to update an address
    public List<PlugKYCListNode> KYCList { get; set; } = new(); // only given when one wants to update the KYC list
}														
public class PlugAddressUpdate {														
    public int? Sequence { get; set; }      // if not set a new address will be created												
    public string Name { get; set; }												
    public string Address1 { get; set; }												
    public string Address2 { get; set; }												
    public string Address3 { get; set; }												
    public string City { get; set; }												
    public string Zip { get; set; }												
    public string Country { get; set; }												
    public string CountryCode { get; set; }												
    public int? LocationCode { get; set; }												
    public string County { get; set; }												
    public string Phone { get; set; }												
    public string Fax { get; set; }												
    public string Mobile { get; set; }												
    public string EMail { get; set; }												
    public string EInvoice { get; set; }												
														
    // help properties														
    public string TypeUsageName { get; set; }												
    public bool MatchAddressUsingType { get; set; } // if true, adress will be matched using type instead of Sequence												
}														
public class PlugCaseEvent {														
    public int? Type { get; set; }												
    public DateTime? EventDate { get; set; }												
    public string Notation { get; set; }												
    public string Program { get; set; }												
    //public int? Session { get; set; }												
    public int? P1 { get; set; }												
    public int? P2 { get; set; }												
    public decimal? D1 { get; set; }												
    public decimal? M1 { get; set; }												
}														
public class PlugCaseVariableUpdate {														
    public int? TypeCode { get; set; }
    public int? Tag { get; set; }
    public string SValue { get; set; }
    public decimal? DValue { get; set; }
    public decimal? MValue { get; set; }
    public bool? BValue { get; set; }
    public int? IValue { get; set; }
    public DateTime? DateValue { get; set; }
}														
public class PlugCaseVariable
{
    public int? TypeCode { get; set; }
    public int? Tag { get; set; }
    public string SValue { get; set; }
    public decimal? DValue { get; set; }
    public decimal? MValue { get; set; }
    public bool? BValue { get; set; }
    public int? IValue { get; set; }
    public DateTime? DateValue { get; set; }
}														
public class PlugExpense {														
    public decimal? Amount { get; set; }												
    public decimal? OpenCharge { get; set; }												
    public int? Code { get; set; }												
    public decimal? VatOut { get; set; }												
}														
public class PlugDebtInsuranceUpdate {														
    public int? Sequence { get; set; }												
    public bool? DeleteRow { get; set; }												
    public int? TypeCode { get; set; }												
    public int? PartSequence { get; set; }												
}														
public class PlugCalculation {														
    public decimal? InvestedAmount { get; set; }												
    public decimal? InvoiceAmount { get; set; }												
    public decimal? Interest { get; set; }												
    public int? Duration { get; set; }												
    public decimal? DownPayment { get; set; }												
    public decimal? ResidualValue { get; set; }												
    public int? Periodicity { get; set; }												
    public int? DurationInMonths { get; set; }												
}														
public class PlugCasePrintGroup {														
    public int? GroupeType { get; set; }												
    public List<PlugCasePrint> PrintList { get; set; } = new();												
}														
public class PlugSplitCase {														
    public bool? Update { get; set; }
    public int? AgreementCode { get; set; }
    public decimal? InvestedAmount { get; set; }
    public int? Duration { get; set; }
    public decimal? InterestRate { get; set; }
    public string Decision { get; set; }
    public int? WorkgroupCode { get; set; }
    public string TopupTarget { get; set; }
    public decimal? AdminFee { get; set; }
    public decimal? DocumentFee { get; set; }
    public decimal? InvoiceFee { get; set; }
    public bool? DoNotCopyDebtInsurance { get; set; }
}														
public class PlugPayoutListNode {														
    public decimal? Amount { get; set; }												
    public DateTime? ValueDate { get; set; }												
    public string InternalAccount { get; set; }												
    public string ForeignAccount { get; set; }												
    public string CustomerRef { get; set; }												
    public string Description { get; set; }												
    public string Cid { get; set; }												
    public bool? CustomerPayout { get; set; }												
    public string Invoice { get; set; }												
    public bool? IsSalesFinance { get; set; }												
    public int? TypeCode { get; set; }												
    public int? LoanTypeCode { get; set; }												
    public string CustomerSSN { get; set; }												
    public string Name { get; set; }												
    public decimal? OrgAmount { get; set; }												
														
    public bool? NotToBeUsed { get; set; }												
    public bool? Verified { get; set; }												
}														
public class PlugCaseDocumentListNode {														
    public int? DocProdCode { get; set; }												
    public string PrintImage { get; set; }												
    public string RawData { get; set; }												
    public string PrintImageFileName { get; set; }												
    public string RawDataFileName { get; set; }												
    public string Note { get; set; }												
    public List<int> ForParts { get; set; } = new();												
}														
														
public class PlugDuplicateHitListNode {														
    public string FirstName { get; set; }												
    public string LastName { get; set; }												
    public string OrgPerNr { get; set; }												
    public string ExternalRef { get; set; }												
    public DateTime? BirthDate { get; set; }												
    public decimal? HitPercent { get; set; }												
    public string Address1 { get; set; }												
    public string City { get; set; }												
    public string Zip { get; set; }												
    public string Country { get; set; }												
    public string Phone { get; set; }												
    public string Mobile { get; set; }												
    public string EMail { get; set; }												
    public string Info { get; set; }												
}														
public class PlugDebtRegisterListNode {														
    public int? TypeCode { get; set; }												
    public decimal? Amount { get; set; }												
    public string Description { get; set; }												
    public string AccountInfo { get; set; }												
    public string Creditor { get; set; }												
    public decimal? InterestRate { get; set; }												
    public decimal? MonthlyAmount { get; set; }												
}
