using Banqsoft.PlugIn;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoC_ScorePlugin
{
    public class MyCreditCheckPlugin : IBqCC
    {
        public IHostCC Host { get; set; }

        public string Name => "PoC CreditCheck Plugin";
        public bool LicenseRequired => false;

        public bool Initialize()
        {
            Host?.Log(1, "[PoC] Initialize called");
           
            return true;
        }

        public bool IsOk() => true;
        public string Info() => "PoC CreditCheck Plugin - hardcoded responses";

        // -------------------------------------------------------
        //  Credit check — hardcoded happy path
        // -------------------------------------------------------
        public bool CreditCheckPerson(string personNumber, decimal amount, decimal ownCapital)
        {
            Host?.Log(1, string.Format("[PoC] CreditCheckPerson called — ssn={0} amount={1}", personNumber, amount));
            return true;
        }

        public bool CreditCheckCompany(string organizationNumber, decimal amount, decimal ownCapital)
        {
            Host?.Log(1, string.Format("[PoC] CreditCheckCompany called — org={0} amount={1}", organizationNumber, amount));
            return true;
        }

        public bool InfoPerson(string personNumber)
        {
            Host?.Log(1, "[PoC] InfoPerson called — " + personNumber);
            return true;
        }

        public bool InfoCompany(string organizationNumber)
        {
            Host?.Log(1, "[PoC] InfoCompany called — " + organizationNumber);
            return true;
        }


        public string GetString(string name)
        {
            Host?.Log(2, "[PoC] GetString: " + name);
            switch (name)
            {
                // 1. --- Hardcoded Decision Values ---
                case "Decision": return "Approved";
                case "Score": return "75";
                case "Rating": return "B";
                case "Notes": return "PoC hardcoded response";

                // 2. --- Demographics / Core Details ---
                case "FirstName": return "Kari";
                case "LastName": return "Hansen";
                case "Sex": return "F";
                case "Address1": return "Storgata 12";
                case "Zip": return "0182";
                case "City": return "Oslo";
                case "Country": return "NO";
                case "CompanyType": return "AS";
                case "Nace": return "64.910";
                case "NaceLabel": return "Finansiell leasing";

                // 3. --- Database Mapping Triggers ---
                case "Sector": return "1";

                // 4. --- EXPECTS VALID XML  ---
                case "PartVarList":
                case "CreateAddressList":
                    return "<root></root>";

                // 5. --- EXPECTS VALID JSON  ---
                case "PartRelations":
                case "KYCList":
                case "DuplicateHitList":
                case "DebtRegisterList":
                case "RelationList":
                case "ActivityList":
                case "PayoutList":
                case "CustomerUpdateList":
                case "DebtInsuranceUpdateList":
                    return "[]"; // Gives the JSON parser a valid empty array string

                // 6. --- Fallback ---
                default:
                    return null;
            }
        }

        public int GetInt(string name)
        {
            Host?.Log(2, "[PoC] GetInt: " + name);
            switch (name)
            {
                case "PayRemarks": return 0;
                case "RiscClass": return 1; // Lower risk class usually avoids crashing rules
                case "NewDuration": return 36;
                default: return 0;
            }
        }

        public decimal GetDecimal(string name)
        {
            Host?.Log(2, "[PoC] GetDecimal: " + name);
            switch (name)
            {
                case "CapitalProfitRate": return 5.5m;
                case "DebtRatio1": return 0.2m;
                case "DebtRatio2": return 0.2m;
                case "MarketValue": return 500000m;
                case "MarketValueRate": return 1.0m;
                case "PayRemarksVal": return 0m;
                case "Upsale": return 0m;
                case "Downsale": return 0m;
                case "CollateralMargin": return 0m;
                case "TotCustPrtfl": return 0m;
                case "NewInterestRate": return 3.99m;
                case "NewCollateralMargin": return 0m;
                case "NewPayoutAmount": return 100000m;
                case "NewCreditLimit": return 250000m;
                case "NewInvestedAmount": return 100000m;
                case "NewAdminFee": return 3490m;
                case "NewDocumentFee": return 950m;
                case "NewInvoiceFee": return 95m;
                default: return 0m;
            }
        }

        public DateTime GetDate(string name)
        {
            Host?.Log(2, "[PoC] GetDate: " + name);
            if (name == "RegistrationDate")
            {
                return new DateTime(2026, 1, 1);
            }
            return DateTime.Now;
        }
        //public decimal GetDecimal(string name) { Host?.Log(2, "[PoC] GetDecimal: " + name); return 0m; }
        public bool GetBool(string name) { Host?.Log(2, "[PoC] GetBool: " + name); return false; }
        //public DateTime GetDate(string name) { Host?.Log(2, "[PoC] GetDate: " + name); return DateTime.MinValue; }

        public string GetLastMessage() => "PoC OK";
        public PlugConst.ErrNumber GetLastErrorNumber() => PlugConst.ErrNumber.OK;

        public string GetRawData(out byte[] data) { data = new byte[0]; return string.Empty; }
        public string GetFormatedData(out byte[] data) { data = new byte[0]; return string.Empty; }
        public string GetSLInfo(int idx, out string val) { val = string.Empty; return string.Empty; }


        // -------------------------------------------------------
        //  SetParam — just log what comes in, ignore it
        // -------------------------------------------------------
        public void SetParam(string name, string val) => Host?.Log(2, string.Format("[PoC] SetParam {0}={1}", name, val));
        public void SetParam(string name, int val) => Host?.Log(2, string.Format("[PoC] SetParam {0}={1}", name, val));
        public void SetParam(string name, decimal val) => Host?.Log(2, string.Format("[PoC] SetParam {0}={1}", name, val));
        public void SetParam(string name, bool val) => Host?.Log(2, string.Format("[PoC] SetParam {0}={1}", name, val));
        public void SetParam(string name, DateTime val) => Host?.Log(2, string.Format("[PoC] SetParam {0}={1}", name, val));

        // -------------------------------------------------------
        //  Search — empty
        // -------------------------------------------------------
        public DataSet SearchParameters() => new DataSet("SearchParameters");
        public DataSet SearchObject() => new DataSet("SearchObject");
    }
}
