using System;
using System.Collections.Generic;
using System.Text;

namespace YourCompany.Plugins.Scoring
{
    // =========================================================
    //  INTERFACES
    // =========================================================

    /// <summary>
    /// Contract every scoring plugin must implement.
    /// </summary>
    public interface IScoringPlugin
    {
        string PluginName { get; }
        string ClassName  { get; }

        /// <summary>
        /// Entry point called by the plugin host.
        /// </summary>
        ScoringPluginResult Execute(IPluginContext context, ISystemParameters system);
    }

    /// <summary>
    /// Thin wrapper around the raw key/value bag the host passes in.
    /// </summary>
    public interface IPluginContext
    {
        string  GetString (string key);
        int     GetInt    (string key);
        decimal GetDecimal(string key);
    }

    /// <summary>
    /// Access to global system / section parameters.
    /// </summary>
    public interface ISystemParameters
    {
        IParamValues GetParamValues();
    }

    public interface IParamValues
    {
        string GetString(string section, string name, string defaultValue);
    }

    // =========================================================
    //  RESULT / DATA MODELS
    // =========================================================

    public class ScoringPluginResult
    {
        // --- Core credit decision ---
        public string Decision    { get; set; }
        public string Score       { get; set; }
        public string Rating      { get; set; }

        // --- Payment remarks ---
        public string PayRemarks1 { get; set; }
        public string PayRemarks2 { get; set; }
        public string PayRemarks3 { get; set; }

        // --- Business / corporate fields ---
        public string RealEstate  { get; set; }
        public string Business1   { get; set; }
        public string Business2   { get; set; }
        public string Business3   { get; set; }
        public string ExtraId     { get; set; }
        public string CompanyType { get; set; }
        public string DateInBr    { get; set; }
        public string Leader      { get; set; }
        public string Nace        { get; set; }
        public string NaceLabel   { get; set; }
        public string Notes       { get; set; }

        // --- Customer info ---
        public CustomerInfo    NewCustomer            { get; set; } = new CustomerInfo();
        public AddressInfo     NewAddress             { get; set; } = new AddressInfo();
        public PrivateCompanyOwnerInfo NewPrivateCompanyOwner { get; set; } = new PrivateCompanyOwnerInfo();

        // --- Flags ---
        public bool UpdatePartClassifications { get; set; }
        public bool UpdatePartVars            { get; set; }

        // --- List fields (raw XML / JSON strings from plugin) ---
        public string PartRelations           { get; set; }
        public string KYCList                 { get; set; }
        public string DuplicateHitList        { get; set; }
        public string DebtRegisterList        { get; set; }
        public string ActivityList            { get; set; }
        public string PayoutList              { get; set; }
        public string CaseDocumentList        { get; set; }
        public string SplitCaseInfo           { get; set; }
        public string CaseVariableList        { get; set; }
        public string CustomerUpdateList      { get; set; }
        public string RawAddressList          { get; set; }
        public string DebtInsuranceUpdateList { get; set; }
        public string AuthorizationList       { get; set; }
        public string Signatories             { get; set; }
        public string PartSignatories         { get; set; }

        // --- Black list ---
        public string BlackListNotes          { get; set; }
        public string ExternalSystemRef       { get; set; }
        public string ExternalRef2            { get; set; }

        // --- Credit report reference ---
        public int    CreditReportSequence    { get; set; }

        // --- Financial key info (one entry per year) ---
        public List<FinancialKeyInfo> FinancialKeyInfoList { get; set; } = new List<FinancialKeyInfo>();
    }

    public class CustomerInfo
    {
        public string LastName       { get; set; }
        public string FirstName      { get; set; }
        public string NewOrgPerNO    { get; set; }
        public string NewExternalRef { get; set; }
        public string Sex            { get; set; }
        public string SubsidiaryNo   { get; set; }
        public string Sector         { get; set; }
        public string Nace           { get; set; }
        public string VatRegNo       { get; set; }
        public string NoAds          { get; set; }
        public string CountryCode    { get; set; }
        public string LangCharCode   { get; set; }
        public string Language       { get; set; }
        public string Confidential   { get; set; }
        public string CustomerState  { get; set; }

        // Raw plugin XML/JSON blobs
        public string PartVars       { get; set; }
        public string PartCreateAddressList { get; set; }
    }

    public class AddressInfo
    {
        public string Address1  { get; set; }
        public string Address2  { get; set; }
        public string Address3  { get; set; }
        public string Zip       { get; set; }
        public string City      { get; set; }
        public string County    { get; set; }
        public string Country   { get; set; }
        public string CountryCharCode { get; set; }
        public string Name      { get; set; }
        public string EMail     { get; set; }
        public string Phone     { get; set; }
        public string Mobile    { get; set; }
        public string Fax       { get; set; }
    }

    public class PrivateCompanyOwnerInfo
    {
        public string LastName                  { get; set; }
        public string FirstName                 { get; set; }
        public string OrgPerNr                  { get; set; }
        public string SearchExternalReference   { get; set; }
    }

    /// <summary>
    /// Financial key figures for a single accounting year.
    /// Money values are decimal; ratio/percentage values are decimal too.
    /// </summary>
    public class FinancialKeyInfo
    {
        public int     CreditReportSequence    { get; set; }
        public string  Year                    { get; set; }
        public string  TaxClass                { get; set; }
        public int     Employees               { get; set; }

        // Money fields
        public decimal Capital                 { get; set; }
        public decimal CapitalTotal            { get; set; }
        public decimal CashBank                { get; set; }
        public decimal CostFinancialGross      { get; set; }
        public decimal CostFinancialNet        { get; set; }
        public decimal EquityLiability         { get; set; }
        public decimal LongTermDebt            { get; set; }
        public decimal NetResult               { get; set; }
        public decimal PropertyImmaterial      { get; set; }
        public decimal Result                  { get; set; }
        public decimal ShareCapital            { get; set; }
        public decimal StockCost               { get; set; }
        public decimal StockValue              { get; set; }
        public decimal TotalAsset              { get; set; }
        public decimal TotalDebt               { get; set; }
        public decimal Turnover                { get; set; }
        public decimal AccountReceivables      { get; set; }
        public decimal LoanCapital             { get; set; }
        public decimal CashFlow                { get; set; }
        public decimal LossBuffer              { get; set; }
        public decimal OperCost                { get; set; }
        public decimal ResultYear              { get; set; }
        public decimal PropOper                { get; set; }
        public decimal PropFin                 { get; set; }
        public decimal PropTot                 { get; set; }
        public decimal ShortTermDebt           { get; set; }
        public decimal ResultOrd               { get; set; }
        public decimal Assets                  { get; set; }
        public decimal Allocations             { get; set; }
        public decimal IncomeFinancialGross    { get; set; }
        public decimal Depreciation            { get; set; }
        public decimal IncomeOther             { get; set; }

        // Ratio / percentage fields (5 decimal places)
        public decimal CapitalRentabilityTotal { get; set; }
        public decimal PctCapital              { get; set; }
        public decimal PctLiquid               { get; set; }
        public decimal PctLiquid2              { get; set; }
        public decimal PctLiquid3              { get; set; }
        public decimal RateCoverage            { get; set; }
        public decimal ResultGrade             { get; set; }
        public decimal CapRntbtyOwn            { get; set; }
    }

    // =========================================================
    //  BASE CLASS – inherit from this for each concrete plugin
    // =========================================================

    /// <summary>
    /// Base class providing helpers for reading the plugin context
    /// and building a <see cref="ScoringPluginResult"/>.
    /// </summary>
    public abstract class ScoringPluginBase : IScoringPlugin
    {
        // Filled by Execute() before RunPlugin() is called
        protected IPluginContext    cc     { get; private set; }
        protected ISystemParameters qSystem { get; private set; }
        protected ScoringPluginResult Result { get; private set; }

        public abstract string PluginName { get; }
        public abstract string ClassName  { get; }

        public ScoringPluginResult Execute(IPluginContext context, ISystemParameters system)
        {
            cc      = context;
            qSystem = system;
            Result  = new ScoringPluginResult();

            ReadCoreFields();
            ReadCustomerFields();
            ReadAddressFields();
            ReadPrivateCompanyOwnerFields();
            ReadListFields();
            ReadFinancialKeyInfoList();

            RunPlugin();

            return Result;
        }

        /// <summary>Override to add plugin-specific logic after base fields are read.</summary>
        protected abstract void RunPlugin();

        // ----------------------------------------------------------
        //  Private field-reading helpers
        // ----------------------------------------------------------

        private void ReadCoreFields()
        {
            Result.Decision    = cc.GetString("Decision");
            Result.Score       = cc.GetString("Score");
            Result.Rating      = cc.GetString("Rating");
            Result.PayRemarks1 = cc.GetString("PayRemarks1");
            Result.PayRemarks2 = cc.GetString("PayRemarks2");
            Result.PayRemarks3 = cc.GetString("PayRemarks3");
            Result.RealEstate  = cc.GetString("RealEstate");
            Result.Business1   = cc.GetString("Business1");
            Result.Business2   = cc.GetString("Business2");
            Result.Business3   = cc.GetString("Business3");
            Result.ExtraId     = cc.GetString("ExtraId");
            Result.CompanyType = cc.GetString("CompanyType");
            Result.DateInBr    = cc.GetString("DateInBr");
            Result.Leader      = cc.GetString("Leader");
            Result.Nace        = cc.GetString("Nace");
            Result.NaceLabel   = cc.GetString("NaceLabel");
            Result.Notes       = cc.GetString("Notes");
            Result.BlackListNotes    = cc.GetString("Notes");           // same key – kept as-is from source
            Result.ExternalSystemRef = cc.GetString("ExternalSystemRef");
            Result.ExternalRef2      = cc.GetString("ExternalRef2");
            Result.UpdatePartClassifications = cc.GetString("UpdatePartClassifications") == "1";
            Result.UpdatePartVars            = cc.GetString("UpdatePartVars") == "1";
        }

        private void ReadCustomerFields()
        {
            var c = Result.NewCustomer;
            c.LastName       = cc.GetString("LastName");
            c.FirstName      = cc.GetString("FirstName");
            c.NewOrgPerNO    = cc.GetString("NewOrgPerNO");
            c.NewExternalRef = cc.GetString("NewExternalRef");
            c.Sex            = cc.GetString("Sex");
            c.SubsidiaryNo   = cc.GetString("SubsidiaryNo");
            c.Sector         = cc.GetString("Sector");
            c.Nace           = cc.GetString("Nace");
            c.VatRegNo       = cc.GetString("VatRegNo");
            c.NoAds          = cc.GetString("NoAds");
            c.CountryCode    = cc.GetString("CountryCharCode");
            c.LangCharCode   = cc.GetString("LangCharCode");
            c.Language       = cc.GetString("Language");
            c.Confidential   = cc.GetString("Confidential");
            c.CustomerState  = cc.GetString("CustomerState");
            c.PartVars              = cc.GetString("PartVarList");
            c.PartCreateAddressList = cc.GetString("CreateAddressList");
        }

        private void ReadAddressFields()
        {
            var a = Result.NewAddress;
            a.Address1       = cc.GetString("Address1");
            a.Address2       = cc.GetString("Address2");
            a.Address3       = cc.GetString("Address3");
            a.Zip            = cc.GetString("Zip");
            a.City           = cc.GetString("City");
            a.County         = cc.GetString("County");
            a.Country        = cc.GetString("Country");
            a.CountryCharCode = cc.GetString("CountryCharCode");
            a.Name           = cc.GetString("AddressName");
            a.EMail          = cc.GetString("EMail");
            a.Phone          = cc.GetString("Phone");
            a.Mobile         = cc.GetString("Mobile");
            a.Fax            = cc.GetString("Fax");
        }

        private void ReadPrivateCompanyOwnerFields()
        {
            var p = Result.NewPrivateCompanyOwner;
            p.LastName                = cc.GetString("PrivateCompanyOwnerLastName");
            p.FirstName               = cc.GetString("PrivateCompanyOwnerFirstName");
            p.OrgPerNr                = cc.GetString("PrivateCompanyOrganizationPersonNumber");
            p.SearchExternalReference = cc.GetString("PrivateCompanyExternalReference");
        }

        private void ReadListFields()
        {
            Result.PartRelations           = cc.GetString("PartRelations");
            Result.KYCList                 = cc.GetString("KYCList");
            Result.DuplicateHitList        = cc.GetString("DuplicateHitList");
            Result.DebtRegisterList        = cc.GetString("DebtRegisterList");
            Result.ActivityList            = cc.GetString("ActivityList");
            Result.PayoutList              = cc.GetString("PayoutList");
            Result.CaseDocumentList        = cc.GetString("CaseDocumentList");
            Result.SplitCaseInfo           = cc.GetString("SplitCaseInfo");
            Result.CaseVariableList        = cc.GetString("CaseVariableList");
            Result.CustomerUpdateList      = cc.GetString("CustomerUpdateList");
            Result.RawAddressList          = cc.GetString("AddressList");
            Result.DebtInsuranceUpdateList = cc.GetString("DebtInsuranceUpdateList");
            Result.AuthorizationList       = cc.GetString("AuthorizationList");
            Result.Signatories             = cc.GetString("Signatories");
            Result.PartSignatories         = cc.GetString("PartSignatories");
        }

        private void ReadFinancialKeyInfoList()
        {
            for (int idx = 0; ; idx++)
            {
                var fki = TryReadFinancialKeyInfo(idx);
                if (fki == null) break;
                Result.FinancialKeyInfoList.Add(fki);
            }
        }

        private FinancialKeyInfo TryReadFinancialKeyInfo(int idx)
        {
            string pre  = string.Format("FKI_{0}/", idx + 1);
            string year = cc.GetString(pre + "Year");
            if (year == null) return null;

            return new FinancialKeyInfo
            {
                CreditReportSequence    = Result.CreditReportSequence,
                Year                    = year,
                TaxClass                = cc.GetString (pre + "TaxClass"),
                Employees               = cc.GetInt    (pre + "Employees"),

                Capital                 = cc.GetDecimal(pre + "Capital"),
                CapitalTotal            = cc.GetDecimal(pre + "CapitalTotal"),
                CashBank                = cc.GetDecimal(pre + "CashBank"),
                CostFinancialGross      = cc.GetDecimal(pre + "CostFinancialGross"),
                CostFinancialNet        = cc.GetDecimal(pre + "CostFinancialNet"),
                EquityLiability         = cc.GetDecimal(pre + "EquityLiability"),
                LongTermDebt            = cc.GetDecimal(pre + "LongTermDebt"),
                NetResult               = cc.GetDecimal(pre + "NetResult"),
                PropertyImmaterial      = cc.GetDecimal(pre + "PropertyImmaterial"),
                Result                  = cc.GetDecimal(pre + "Result"),
                ShareCapital            = cc.GetDecimal(pre + "ShareCapital"),
                StockCost               = cc.GetDecimal(pre + "StockCost"),
                StockValue              = cc.GetDecimal(pre + "StockValue"),
                TotalAsset              = cc.GetDecimal(pre + "TotalAsset"),
                TotalDebt               = cc.GetDecimal(pre + "TotalDebt"),
                Turnover                = cc.GetDecimal(pre + "Turnover"),
                AccountReceivables      = cc.GetDecimal(pre + "AccountReceivables"),
                LoanCapital             = cc.GetDecimal(pre + "LoanCapital"),
                CashFlow                = cc.GetDecimal(pre + "CashFlow"),
                LossBuffer              = cc.GetDecimal(pre + "LossBuffer"),
                OperCost                = cc.GetDecimal(pre + "OperCost"),
                ResultYear              = cc.GetDecimal(pre + "ResultYear"),
                PropOper                = cc.GetDecimal(pre + "PropOper"),
                PropFin                 = cc.GetDecimal(pre + "PropFin"),
                PropTot                 = cc.GetDecimal(pre + "PropTot"),
                ShortTermDebt           = cc.GetDecimal(pre + "ShortTermDebt"),
                ResultOrd               = cc.GetDecimal(pre + "ResultOrd"),
                Assets                  = cc.GetDecimal(pre + "Assets"),
                Allocations             = cc.GetDecimal(pre + "Allocations"),
                IncomeFinancialGross    = cc.GetDecimal(pre + "IncomeFinancialGross"),
                Depreciation            = cc.GetDecimal(pre + "Depreciation"),
                IncomeOther             = cc.GetDecimal(pre + "IncomeOther"),

                CapitalRentabilityTotal = cc.GetDecimal(pre + "CapitalRentabilityTotal"),
                PctCapital              = cc.GetDecimal(pre + "PctCapital"),
                PctLiquid               = cc.GetDecimal(pre + "PctLiquid"),
                PctLiquid2              = cc.GetDecimal(pre + "PctLiquid2"),
                PctLiquid3              = cc.GetDecimal(pre + "PctLiquid3"),
                RateCoverage            = cc.GetDecimal(pre + "RateCoverage"),
                ResultGrade             = cc.GetDecimal(pre + "ResultGrade"),
                CapRntbtyOwn            = cc.GetDecimal(pre + "CapRntbtyOwn"),
            };
        }

        // ----------------------------------------------------------
        //  Encoding helper (windows-1252 byte arrays → string)
        // ----------------------------------------------------------
        protected static string DecodeWindows1252(byte[] data)
        {
            return Encoding.GetEncoding("windows-1252").GetString(data);
        }
    }

    // =========================================================
    //  EXAMPLE CONCRETE PLUGIN
    // =========================================================

    /// <summary>
    /// Rename / replace this with your actual plugin implementation.
    /// </summary>
    public class ExampleScoringPlugin : ScoringPluginBase
    {
        public override string PluginName => "ExampleScoringPlugin";
        public override string ClassName  => typeof(ExampleScoringPlugin).FullName;

        protected override void RunPlugin()
        {
            // All fields already loaded into Result by the base class.
            // Add your scoring / decision logic here.

            // Example: override Decision if Score is suspiciously empty
            if (string.IsNullOrEmpty(Result.Decision) && string.IsNullOrEmpty(Result.Score))
            {
                Result.Decision = "MANUAL_REVIEW";
            }
        }
    }

    // =========================================================
    //  MINIMAL STUB IMPLEMENTATIONS (for unit-testing / dev)
    // =========================================================

    /// <summary>
    /// Dictionary-backed context – useful for unit tests.
    /// </summary>
    public class DictionaryPluginContext : IPluginContext
    {
        private readonly Dictionary<string, string> _data;

        public DictionaryPluginContext(Dictionary<string, string> data)
        {
            _data = data ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public string  GetString (string key) => _data.TryGetValue(key, out var v) ? v : null;
        public int     GetInt    (string key) { int    r; int.TryParse    (GetString(key), out r); return r; }
        public decimal GetDecimal(string key) { decimal r; decimal.TryParse(GetString(key),
                                                    System.Globalization.NumberStyles.Any,
                                                    System.Globalization.CultureInfo.InvariantCulture, out r);
                                                return r; }
    }
}
