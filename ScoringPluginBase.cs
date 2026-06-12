using System.Text;

namespace SNNF.BQ.Plugins.Scoring;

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
