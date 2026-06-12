using System;
using System.Collections;
using Banqsoft.PlugIn;
using System.Reflection;
using System.Data;
using System.Xml;
using System.IO;
using System.Text;
using qapi;
using Banqsoft.Banqlib;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Linq;

/// <summary>
/// Summary description for CreditPlugin.
/// </summary>
public class CreditPlugin : BasePlugin, IHostCC
{
    private static Hashtable LoadedAssemblies = new Hashtable();
    private string PluginName;
    private string ClassName;
    private IBqCC cc = null;
    private string DefSectionName = "CCTest";

    private qPart cust = null;
    private qDecimal custDebtPercentage;
    private qPart _dealer = null;
    private bool _dealerFetched = false;
    private qSalesperson _seller = null;
    private bool _sellerFetched = false;
    private bool custIsMainBuyer;
    private int custCaseRole = qSystem.NULL;
    private qCreditScoring cs = null;
    private int csSeq = qSystem.NULL;
    private qPart NewCust = null;
    private qPart NewPrivateCompanyOwner = null;
    private qPartAddress NewAddress = null;
    private qCase account = null;
    private string PersonNumber = null;
    private int requestingOrganization = qSystem.NULL;
    private string CustData = null; // serialized customer data
    private string Email = null;
    private string mobileNumber = null;
    private string _DocXMLString = null;
    private List<PlugRelationListNode> PlugPartRelations = null;
    public List<wRelationListNode> PartRelationList = null;
    public List<PlugKYCListNode> PlugPartKYCList = null;
    public List<PlugDuplicateHitListNode> PlugPartDuplicateHitList = null;
    public List<PlugDebtRegisterListNode> PlugDebtRegisterList = null;
    public PlugSplitCase PlugSplitCaseInfo = null;
    public string BlackListNotes = null;

    private bool IndependentScore = false;
    private qMoney CreditAmount = null;

    public qCreditReport ccr = null;
    public ArrayList csLines = null;
    public qModule module = null;
    private qCreditScoringLine normScoreLine = null;
    private qCreditScoringLine normRateLine = null;

    // object info, needed by CreditInform module.
    bool o_infoValid = false;
    string o_make = null;
    string o_model = null;
    string o_year = null;
    qMoney o_price = null;
    int o_periods = qSystem.NULL;

    private string SearchLastName = null;
    private string SearchFirstName = null;
    private string SearchExternalRef = null;
    private string SearchPersonnumber = null;
    private string SearchZip = null;
    private qDate SearchBirthDate = null;
    private string SearchVatRegNo = null;
    private string RawAddressList = null;
    public bool UpdatePartRelations = false;
    public qCreditRelations ChooseDuplicate;
    public bool? CreateDuplicate;

    public bool CaseScore = false;
    public qPart CaseScoreMainCustomer = null;
    public bool UpdatePartClassifications = false;
    public bool UpdatePartVars = false;
    public bool TriggerRecalculate = false;  // trigger a recalculation after scoring is done
    public bool TriggerArchiving = false;    // trigger archiving after scoring is done

    private DateTime? CallStart = DateTime.Now;

    public CreditPlugin()
    {
    }

    private qPart dealer
    {
        get
        {
            if (_dealer == null && !_dealerFetched && account != null)
            {
                _dealer = qPart.Get(account.Dealer);
                _dealerFetched = true;
            }
            return _dealer;
        }
    }

    private qSalesperson seller
    {
        get
        {
            if (_seller == null && !_sellerFetched && account != null)
            {
                _seller = qSalesperson.Get(account.Seller);
                _sellerFetched = true;
            }
            return _seller;
        }
    }

    private qPart MainCustomer
    {
        get
        {
            if (custIsMainBuyer && cust != null)
            {
                return cust;
            }
            else if (account != null)
            {
                return account.MainCustomer;
            }
            return null;
        }
    }

    private qPart CoBuyer
    {
        get
        {
            if (!custIsMainBuyer && cust != null)
            {
                return cust;
            }
            else if (account != null)
            {
                return account.FirstCobuyer;
            }
            return null;
        }
    }

    private qPart PartByCaseRole(int caseRole)
    {
        return account != null ? account.CustomerByCaseRole(caseRole) : null;
    }

    /// <summary>
    /// Get a ready to use CreditPlugin
    /// </summary>
    /// <param name="sectionName"></param>
    /// <returns></returns>
    public static CreditPlugin Get(string sectionName, string pluginType)
    {
        CreditPlugin plug = null;
        qParamValues pv = qSystem.getParamValues();
        if (!pv.getBoolean(sectionName, "Enabled", true))
        {
            throw new qBLException(ErrCodes.E_INTERNAL_ERROR_1, "plugin not enabled");
        }
        string pluginName = pv.getStringR(sectionName, "PluginName", true);
        if (pluginName == null) { throw new qBLException(); }
        string className = pv.getStringR(sectionName, "ClassName", true);
        if (className == null) { throw new qBLException(); }
        plug = GetPlugin(pluginName, className);
        if (plug == null)
        {
            throw new qBLException(ErrCodes.E_INTERNAL_ERROR_1, "Failed to load plugin=" + pluginName);
        }
        plug.DefSectionName = sectionName;
        plug.Initialize(pluginType);
        return plug;
    }

    public static CreditPlugin GetPlugin(string pluginName, string className)
    {
        CreditPlugin plug = null;
        lock (typeof(CreditPlugin))
        {
            Assembly a = null;
            try
            {
                string fname = pluginName;
                if (fname.IndexOfAny(new char[] { '\\', '/' }) < 0)
                {
                    fname = qSystem.getPlugInPath() + pluginName;
                }
                a = Assembly.LoadFrom(fname);
            }
            catch (Exception ee)
            {
                G.debug(0, "Failed to load plugin=" + pluginName + " : " + ee.Message);
                return null;
            }

            Type tcc = a.GetType(className, false);
            if (tcc == null)
            {
                G.debug(0, "Cannot find classname " + className + " in plugin " + pluginName);
                return null;
            }
            Type tcc2 = tcc.GetInterface("IBqCC");
            if (tcc2 == null)
            {
                G.debug(0, "Cannot find interface IBqCC in plugin " + pluginName);
                return null;
            }
            plug = new CreditPlugin();
            plug.PluginName = pluginName;
            plug.ClassName = className;
            plug.cc = (IBqCC)Activator.CreateInstance(tcc);
            plug.cc.Host = plug;
            string yy = plug.cc.Info();
            G.debug(0, "PLUGIN: loaded plugin " + pluginName + " : " + yy);
        }
        return plug;
    }

    public void Initialize(string pluginType)
    {
        if (!cc.Initialize())
        {
            G.debug(0, "CC failed:" + cc.GetLastErrorNumber().ToString() + ":" + cc.GetLastMessage());
            throw new qBLException(MapCCError(cc.GetLastErrorNumber()), cc.GetLastMessage());
        }
        if (cc.LicenseRequired)
        {
            qLicense.MkCheckLicense("Plugin_" + pluginType, true, 6, true);
        }
    }

    // IHostCC functions
    public void Log(int level, string s)
    {
        G.debug(level, s);
    }

    public string GetParam(string section, string name, string def)
    {
        if (section == null) section = DefSectionName;
        string val = null;
        if (name != null && name.StartsWith(@"$Encrypted_"))
        {
            name = name.Replace(@"$Encrypted_", "");
            val = qSystem.getParamValues().getString(section, name, def);
            if (val != null) { val = TwoWayCrypt.Decrypt(val); }
        }
        else
        {
            val = qSystem.getParamValues().getString(section, name, def);
        }
        return val;
    }

    public override string GetExtraInfoString(string name)
    {
        var baseResult = base.GetExtraInfoString(name);
        if (baseResult != null) return baseResult;

        if (name == "CuMilitary")
        {
            if (cust != null && cust.Military != qSystem.cNULL) { return cust.Military.ToString(); }
        }
        else if (name == "CuHousing")
        {
            if (cust != null && cust.Housing != qSystem.cNULL) { return cust.Housing.ToString(); }
        }
        else if (name == "CuEmployment")
        {
            if (cust != null && cust.EmploymentType != qSystem.cNULL)
            {
                qEmploymentType emt = qEmploymentType.Get(cust.EmploymentType);
                if (emt != null) { return emt.Code.ToString(); }
            }
        }
        else if (name == "CuName")
        {
            if (cust != null && cust.Name != null) { return cust.Name; }
        }
        else if (name == "SearchLastName")
        {
            return SearchLastName;
        }
        else if (name == "SearchFirstName")
        {
            return SearchFirstName;
        }
        else if (name == "SearchExternalRef")
        {
            return SearchExternalRef;
        }
        else if (name == "SearchPersonnumber")
        {
            return SearchPersonnumber;
        }
        else if (name == "SearchZip")
        {
            return SearchZip;
        }
        else if (name == "SearchVatRegNo")
        {
            return SearchVatRegNo;
        }
        else if (name == "o_Make")
        {
            FetchObjectInfo();
            return o_make;
        }
        else if (name == "o_Model")
        {
            FetchObjectInfo();
            return o_model;
        }
        else if (name == "o_Year")
        {
            FetchObjectInfo();
            return o_year;
        }
        else if (name == "UserId")
        {
            return qSystem.getUser().UserId;
        }
        else if (name == "DatabaseName") //EJ27659
        {
            return qSystem.getDatabaseName(qSystem.getContext().session.dbidx);
        }
        else if (name == "PlugInPath")
        {
            return qSystem.getPlugInPath();
        }
        else if (name == "OrganizationName")
        {
            if (account != null)
            {
                qOrganization org = qOrganization.Get(account.GetOrganization());
                if (org != null) { return org.Name; }
            }
        }
        else if (name == "ExternalSystemRef")
        {
            if (account != null)
            {
                return account.ExternalSystemRef;
            }
        }
        else if (name == "CuZIP")
        {
            if (cust != null && cust.MainAddress != null)
            {
                return cust.MainAddress.Zip;
            }
        }
        else if (name == "CustData")
        {
            return CustData;
        }
        else if (name != null && name.StartsWith("$ORG_") && name.Length > 5)
        {
            int organization = 0;
            if (account != null)
            {
                organization = account.GetOrganization();
            }
            else if (requestingOrganization != qSystem.NULL)
            {
                organization = requestingOrganization;
            }
            else
            {
                organization = qOrganization.getDefaultOrg();
            }
            return qPluginOrgParams.GetValue(module.Sequence, organization, name.Substring(5));
        }
        else if (name == "CustEmail")
        {
            if (cust != null && cust.MainAddress != null)
            {
                return cust.MainAddress.EMail;
            }
        }
        else if (name == "CustMobileNumber")
        {
            if (cust != null && cust.MainAddress != null)
            {
                if (!cust.MainAddress.Mobile.IsNullOrWhiteSpace())
                {
                    return cust.MainAddress.Mobile;
                }
                else
                {
                    return cust.MainAddress.Phone;
                }
            }
        }
        else if (name == "Email")
        {
            return Email;
        }
        else if (name == "MobileNumber")
        {
            return mobileNumber;
        }
        else if (name == "DocXMLData")
        {
            if (_DocXMLString == null && account != null)
            {
                _DocXMLString = new qDocuments(true).GenerateCaseScoringString(account, !qSystem.getParamValues().getBoolean("PreView", "IncEngForCaseScoring", false));
            }
            return _DocXMLString;
        }
        else if (name != null && name.Contains("$RAW_CR_DATA"))
        {
            if (csSeq == qSystem.NULL)
            {
                return null;
            }
            string plugintype = null;
            bool isCaseScoring = false;
            qPart part = null;

            if (name.StartsWith("$RAW_CR_DATA_") && name.Length > 13)
            {
                plugintype = name.Substring(13);
                part = cust ?? MainCustomer;
            }
            else if ((name.StartsWith("Customer_$RAW_CR_DATA_") && name.Length > 22))
            {
                plugintype = name.Substring(22);
                part = MainCustomer;
            }
            else if (name.StartsWith("CoBuyer_$RAW_CR_DATA_") && name.Length > 21)
            {
                plugintype = name.Substring(21);
                part = CoBuyer;
            }
            else if (name.StartsWith("Case_$RAW_CR_DATA_") && name.Length > 18)
            {
                plugintype = name.Substring(18);
                isCaseScoring = true;
            }
            else if (name.StartsWith("CaseRole_$RAW_CR_DATA_") && name.Length > 24)
            {
                plugintype = name.Substring(24);
                int caseRoleId = 0;
                if (int.TryParse(name.Substring(22, 2), out caseRoleId))
                {
                    part = PartByCaseRole(caseRoleId);
                }
            }

            if (plugintype.IsNullOrWhiteSpace() || (part == null && !isCaseScoring))
            {
                return null;
            }

            string[] pluginTypeSplit = plugintype.Split('|');
            bool returnBase64 = false;
            if (pluginTypeSplit.Length > 1)
            {
                plugintype = pluginTypeSplit[0];
                returnBase64 = pluginTypeSplit[1].ToLowerAndTrim() == "base64";
            }

            qCreditReport crr = qCreditReport.GetWPluginType(csSeq, part?.Id ?? vRS.iNULL, plugintype);
            if (crr == null) { return null; }
            qDocData dd = qDocData.Get(crr.RawReport);
            if (dd == null) { return null; }
            byte[] data = dd.GetData();
            if (data == null || data.Length < 1) { return null; }

            if (returnBase64)
            {
                return Convert.ToBase64String(data);
            }
            else
            {
                return Encoding.GetEncoding("windows-1252").GetString(data);
            }
        }
        else if (name == "RemarksList")
        {
            if (cust != null && cust.V21Customer != qSystem.NULL)
            {
                return GetReviewRemarksList(cust.V21Customer);
            }
        }
        else if (name == "CaseVariableList")
        {
            if (account != null)
            {
                List<qCaseVariable> caseVarList = qCaseVariable.GetList(account.CaseId);
                StringWriter tempWriter = new StringWriter();
                XmlTextWriter xmlw = new XmlTextWriter(tempWriter);
                xmlw.WriteStartElement("CASEVARLIST");
                foreach (qCaseVariable caseVar in caseVarList)
                {
                    if (cust != null && caseVar.Tag != vRS.iNULL && caseVar.Tag != cust.Id)
                    {
                        continue;
                    }
                    qCaseVariableType caseType = qCaseVariableType.Get(caseVar.VariableType);
                    xmlw.WriteStartElement("PARTVAR");
                    WriteElement(xmlw, "CODE", caseType.Code.ToString());
                    string value = null;
                    if (caseType.Type == (int)qCaseVariableType.DataTypeList.MoneyTextbox)
                    {
                        if (caseVar.Mvalue != null && caseVar.Mvalue != vRS.dNULL)
                            value = caseVar.Mvalue.ToString();
                    }
                    else if (caseType.Type == (int)qCaseVariableType.DataTypeList.StringTextbox)
                    {
                        if (caseVar.Svalue != null)
                            value = caseVar.Svalue;
                    }
                    else if (caseType.Type == (int)qCaseVariableType.DataTypeList.IntTextbox)
                    {
                        if (caseVar.Ivalue != vRS.iNULL)
                            value = caseVar.Ivalue.ToString();
                    }
                    else if (caseType.Type == (int)qCaseVariableType.DataTypeList.DecimalTextbox)
                    {
                        if (caseVar.Dvalue != null && caseVar.Dvalue != vRS.dNULL)
                            value = caseVar.Dvalue.ToString();
                    }
                    else if (caseType.Type == (int)qCaseVariableType.DataTypeList.Checkbox)
                    {
                        value = caseVar.Bvalue.ToString();
                    }
                    else if (caseType.Type == (int)qCaseVariableType.DataTypeList.DropDownList)
                    {
                        if (caseVar.Ivalue != vRS.iNULL)
                            value = caseVar.Ivalue.ToString();
                    }
                    else if (caseType.Type == (int)qCaseVariableType.DataTypeList.DualIntTextBox)
                    {
                        if (caseVar.Ivalue != vRS.iNULL)
                            value = caseVar.Ivalue.ToString();
                    }
                    if (value != null)
                    {
                        WriteElement(xmlw, "VALUE", value);
                        WriteElement(xmlw, "TEXT", caseType.Text);
                        WriteElement(xmlw, "DATATYPE", qCaseVariableType.MapTypeName(caseType.Type));
                    }
                    xmlw.WriteEndElement();
                }
                xmlw.WriteEndElement();
                xmlw.Flush();
                return tempWriter.ToString();
            }
        }
        else if (name == "LanguageCharCode")
        {
            return qSystem.getContext().session.LanCharCode;
        }
        else if (name == "ContractName")
        {
            if (account != null) { return account.ContractName; }
        }
        else if (name == "DealerName")
        {
            if (dealer != null) { return dealer.Name; }
        }
        else if (name == "SellerAgentNo")
        {
            if (seller != null) { return seller.AgentNo; }
        }
        else if (name == "SellerName")
        {
            if (seller != null) { return seller.Seller; }
        }
        else if (name == "DealerOrganizationNumber")
        {
            if (dealer != null) { return dealer.OrgPerNr; }
        }
        else if (name == "PartRelations")
        {
            if (cust != null)
            {
                List<wRelationListNode> list = qPartRelation.GetRelations(true, cust.Id);
                if (list != null && list.Count > 0)
                {
                    List<PlugRelationListNode> plugList = new List<PlugRelationListNode>();
                    foreach (wRelationListNode relm in list)
                    {
                        PlugRelationListNode m = new PlugRelationListNode();
                        m.FirstName = relm.FirstName;
                        m.LastName = relm.LastName;
                        m.OrgPerNr = relm.OrgPerNr;
                        m.V21Customer = relm.V21Customer;
                        m.Validated = relm.Validated;
                        m.BirthDate = relm.BirthDate;
                        m.UsageName = relm.UsageName;
                        m.RelationTypeName = relm.RelationTypeName;
                        if (relm.Details != null && relm.Details.Count > 0)
                        {
                            m.Details = new List<PlugRelationDetailListNode>();
                            foreach (wRelationDetailListNode relmd in relm.Details)
                            {
                                PlugRelationDetailListNode md = new PlugRelationDetailListNode();
                                md.DetailTypeName = relmd.DetailTypeName;
                                md.DetailTypeCode = relmd.DetailTypeCode;
                                md.UsageName = relmd.UsageName;
                                md.ValueText = relmd.ValueText;
                                m.Details.Add(md);
                            }
                        }
                        plugList.Add(m);
                    }
                    return JsonConvert.SerializeObject(plugList);
                }
            }
        }
        else if (name == "PartSignatories")
        {
            if (cust != null)
            {
                return qPartSignatory.GetList(cust.Id)?.Select(signatory => new PlugPartSignatory
                {
                    AuthLevel = qPartSignatory.MapAuthLevelUsageName(signatory.AuthLevel),
                    AuthorizationCode = signatory.AuthorizationCode,
                    AuthorizationName = signatory.AuthorizationName,
                    Automatic = signatory.Automatic,
                    BirthDate = signatory.BirthDate.ToNullable(),
                    EMail = signatory.EMail,
                    FirstName = signatory.FirstName,
                    Group = signatory.Group.ToNullable(),
                    Info = signatory.Info,
                    LastName = signatory.LastName,
                    Mandatory = signatory.Mandatory,
                    Name = signatory.Name,
                    PerNo = signatory.PerNo,
                    Phone = signatory.Phone,
                    RoleCode = signatory.RoleCode.ToNullable(),
                    RoleName = signatory.RoleName,
                    Type = util.MapEnum<qPartSignatory.TypeEnum>(signatory.Type.ToNullable()),
                    UsedWhen = signatory.UsedWhen,
                    User = signatory.User.ToNullable()
                }).ConvertToJson();
            }
        }
        else if (name == "Dealer")
        {
            return FillPlugCustomer(dealer).ConvertToJson();
        }
        else if (name == "Customer")
        {
            return FillPlugCustomer(cust).ConvertToJson();
        }
        else if (name == "Agreement")
        {
            return FillPlugAgreement(account?.AgreementObj, account?.CampaignObj).ConvertToJson();
        }
        else if (name != null && (name.StartsWith("ConsentDataCustomerGet") || name.StartsWith("ConsentDataCoBuyerGet") || name.StartsWith("ConsentDataGet")))
        {
            qPart part = null;
            if (name.StartsWith("ConsentDataGet"))
            {
                part = cust;
            }
            else
            {
                part = name.StartsWith("ConsentDataCustomerGet") ? MainCustomer : CoBuyer;
            }
            if (part == null || account == null) { return null; }

            int documentDefintionCode = vRS.iNULL;
            if (name.Contains("_"))
            {
                string[] nameSplit = name.Split('_');
                if (nameSplit.Length > 1)
                {
                    documentDefintionCode = nameSplit[1].ToInt();
                }
            }
            if (documentDefintionCode == vRS.iNULL)
            {
                documentDefintionCode = qSystem.getParamValues().getString("BQ_CONSENT_SERVICE", "ConsentDocType", null).ToInt();
            }
            if (documentDefintionCode == vRS.iNULL) { return null; }

            qCasePrint casePrint = qCasePrint.GetDataDoc(account, part.Id, documentDefintionCode);
            if (casePrint == null || (casePrint.XmlData == vRS.iNULL && casePrint.PrintImage == vRS.iNULL))
            {
                return null;
            }
            return qDocData.Get(casePrint.XmlData, true)?.GetDataAsBase64() ?? qDocData.Get(casePrint.PrintImage, true)?.GetDataAsBase64();
        }
        else if (name == "CaseEvents")
        {
            if (account != null) { return FillPlugCaseEvents(account).ConvertToJson(); }
        }
        else if (name == "GetCaseDocumentsInfo")
        {
            if (account != null) { return FillPlugCaseDocumentsInfo(account).ConvertToJson(); }
        }
        else if (name == "ChooseDuplicate")
        {
            if (ChooseDuplicate != null)
            {
                return new PlugDuplicateHitListNode
                {
                    FirstName = ChooseDuplicate.FirstName,
                    LastName = ChooseDuplicate.LastName,
                    OrgPerNr = ChooseDuplicate.Ssn,
                    ExternalRef = ChooseDuplicate.ExternalRef,
                    BirthDate = ChooseDuplicate.BirthDate.ToNullable(),
                    HitPercent = ChooseDuplicate.D1.ToNullable(),
                    Address1 = ChooseDuplicate.Address1,
                    City = ChooseDuplicate.City,
                    Country = ChooseDuplicate.Country,
                    Zip = ChooseDuplicate.Zip,
                    Phone = ChooseDuplicate.Phone,
                    Mobile = ChooseDuplicate.Mobile,
                    EMail = ChooseDuplicate.EMail,
                    Info = ChooseDuplicate.Info
                }.ConvertToJson();
            }
        }
        else if (name == "LastConfirmIdenditySessionId")
        {
            return qDocumentSigning.LastConfirmIdenditySessionId(account);
        }
        else if (name == "BlackListNotes")
        {
            return BlackListNotes;
        }
        return null;
    }

    public static List<PlugCasePrint> FillPlugCasePrints(List<qCasePrint> casePrints)
    {
        if (casePrints == null) { return null; }
        List<PlugCasePrint> plugCasePrints = new List<PlugCasePrint>();
        foreach (qCasePrint casePrint in casePrints)
        {
            List<qCaseDocuments> caseDocuments = qCaseDocuments.GetList(casePrint.Sequence);
            PlugCasePrint m = new PlugCasePrint
            {
                GeneratedDate = casePrint.OutDate.ToNullable(),
                IsCancelled = casePrint.Canceled,
                IsUploaded = casePrint.Uploaded.ToNullable(),
                IsReceived = caseDocuments.Any(caseDocument => caseDocument.InDate != null),
                ReceivedDate = caseDocuments.FirstOrDefault(caseDocument => caseDocument.InDate != null)?.InDate?.ToNullable(),
                Archived = casePrint.Archived.ToNullable(),
                ExtName = casePrint.ExtName,
                ExtUrl = casePrint.ExtUrl,
                ArchiveId = casePrint.ArchiveId,
                Documents = caseDocuments.Select(caseDocument => new PlugDocProd
                {
                    Code = caseDocument.DocProdObj?.Code.ToNullable(),
                    Type = caseDocument.DocProdObj?.Type,
                    Text = caseDocument.DocProdObj?.TextTrans
                }).ToList()
            };
            if (casePrint.DsSent)
            {
                qDocumentSigning docsign = qDocumentSigning.GetWithCasePrint(casePrint.Sequence);
                if (docsign != null)
                {
                    m.Signers = new List<PlugDocumentSigner>();
                    foreach (qDocumentSigner sign in docsign.SignerList)
                    {
                        PlugDocumentSigner plugSign = new PlugDocumentSigner();
                        plugSign.SSN = sign.OrgPerNr;
                        plugSign.LastName = sign.LastName;
                        plugSign.FirstName = sign.FirstName;
                        plugSign.SignedBy = sign.SignedBy;
                        plugSign.ArchiveId = sign.ArchiveId;
                        m.Signers.Add(plugSign);
                    }
                }
            }
            plugCasePrints.Add(m);
        }
        return plugCasePrints;
    }

    public static PlugCalculation FillPlugCalculation(qCalculation calculation)
    {
        if (calculation == null) { return null; }
        return new PlugCalculation
        {
            DownPayment = calculation.FirstPayment.ToNullable(),
            Duration = calculation.Duration.ToNullable(),
            Interest = calculation.Interest.ToNullable(),
            InvestedAmount = calculation.InvestedAmount.ToNullable(),
            ResidualValue = calculation.FinalPayment.ToNullable(),
            Periodicity = calculation.PeriodicityObj?.Months,
            DurationInMonths = calculation.GetDurationInMonths()
        };
    }

    public static PlugAgreement FillPlugAgreement(qAgreement agreement, qCampaign campaign)
    {
        if (agreement == null) { return null; }
        if (campaign != null)
        {
            if (campaign.UseDownpayment)
            {
                agreement.FirstPaymentProcentageMax = campaign.DownpaymentMax;
                agreement.FirstPaymentProcentageMin = campaign.DownpaymentMin;
                agreement.FirstPaymentProcentage = campaign.Downpayment;
            }
        }
        return new PlugAgreement
        {
            Sequence = agreement.AgreementId.ToNullable(),
            Code = agreement.Code.ToNullable(),
            ContractType = agreement.CaseType.ToNullable(),
            ExternalTitle = agreement.ExternalTitle,
            Name = agreement.Title,
            Product = FillPlugProduct(agreement.AtObj),
            PurposeCode = qLoanPurpose.Get(agreement.LoanPurpose)?.Code,
            DownPaymentPercentageBaseAmountType = agreement.DownpaymentPercentageBaseAmountType.ToNullable(),
            DownPaymentPctDefault = agreement.FirstPaymentProcentage.ToNullable(),
            DownPaymentPctMax = agreement.FirstPaymentProcentageMax.ToNullable(),
            DownPaymentPctMin = agreement.FirstPaymentProcentageMin.ToNullable(),
            ResidualValuePercentageBaseAmountType = agreement.ResidualValuePercentageBaseAmountType.ToNullable()
        };
    }

    public static List<PlugExpense> FillPlugExpense(List<wCaseExpense> expenses)
    {
        return expenses?
            .Where(expense => expense != null)?
            .Select(delegate (wCaseExpense expense)
            {
                PlugExpense plugExpense = new PlugExpense
                {
                    Amount = expense.Amount,
                    Code = expense.BudgetCode,
                    VatOut = (qCaseExpense.Get(expense.Sequence.ToSimpleValue())?.VatOut).ToNullable(),
                    OpenCharge = expense.OpenCharge
                };
                if (plugExpense.VatOut == null && expense.BudgetClass != null)
                {
                    plugExpense.VatOut = new qCaseExpense
                    {
                        Amount = expense.Amount.ToQMoney(),
                        OpenCharge = expense.OpenCharge.ToQMoney(),
                        BudgetClass = expense.BudgetClass.ToSimpleValue()
                    }.VatOut.ToNullable();
                }
                return plugExpense;
            })?
            .ToList();
    }

    public static List<PlugCaseVariable> FillPlugCaseVariables(List<wCaseVariable> caseVariables)
    {
        return caseVariables?
            .Where(caseVariable => caseVariable != null)?
            .Select(caseVariable => new PlugCaseVariable
            {
                BValue = caseVariable.BValue,
                DateValue = caseVariable.DateValue,
                DValue = caseVariable.DValue,
                IValue = caseVariable.IValue,
                MValue = caseVariable.MValue,
                SValue = caseVariable.SValue,
                TypeCode = qCaseVariableType.Get(caseVariable.CaseVariableType)?.Code
            })?
            .Where(caseVariable => caseVariable.TypeCode != null)?
            .ToList();
    }

    public static PlugProduct FillPlugProduct(qAccountType accountType)
    {
        if (accountType == null) { return null; }
        return new PlugProduct
        {
            Code = accountType.Code.ToNullable(),
            Name = accountType.Text,
            Sequence = accountType.V21Sequence.ToNullable(),
            Category = util.MapEnum<PlugProduct.CategoryEnum>(accountType.Cat)
        };
    }

    public static PlugCustomer FillPlugCustomer(qPart cu)
    {
        if (cu == null) { return null; }
        PlugCustomer pcu = new PlugCustomer
        {
            LastName = cu.OrgLastName,
            FirstName = cu.FirstName,
            OrgPerNr = cu.OrgPerNr,
            V21Customer = cu.V21Customer.ToNullable(),
            BirthDate = cu.BirthDate.ToNullable(),
            CreditAccount = cu.CreditAccount,
            Employer = cu.Employer
        };
        if (cu.Sex != qSystem.cNULL) { pcu.Sex = cu.Sex.ToString(); }
        qSector sect = qSector.GetWithSequence(cu.Sector);
        if (sect != null)
        {
            pcu.SectorLabel = sect.Label;
            pcu.Type = util.bqShort2Int(sect.Type);
        }
        pcu.ActivityLabel = qEconomicActivity.MapCodeToLabel(cu.Activity);
        pcu.VatRegNo = cu.VatRegNo;
        pcu.PassportInfo = cu.PassportInfo;
        pcu.ExternalRef = cu.ExternalRef;

        List<qPartAddress> addrList = qPartAddress.GetAddresses(cu.Id);
        if (addrList != null && addrList.Count > 0)
        {
            pcu.AddressList = new List<PlugAddress>();
            foreach (qPartAddress addr in addrList)
            {
                PlugAddress m = new PlugAddress();
                qAddressType adt = addr.TypeObj;
                if (adt != null)
                {
                    m.TypeName = adt.Text;
                    m.TypeUsageName = qAddressType.MapAddressTypeUsageName(adt.Usage);
                }
                m.Sequence = addr.Sequence;
                m.Name = addr.Name;
                m.Address1 = addr.Address1;
                m.Address2 = addr.Address2;
                m.Address3 = addr.Address3;
                m.City = addr.City;
                m.Zip = addr.Zip;
                m.Country = addr.Country;
                qCountry co = qCountry.GetV21(addr.CountryCode);
                if (co != null) { m.CountryCharCode = co.CharCode; }
                m.County = addr.County;
                m.LocationCode = addr.LocationCode.ToNullable();
                m.Phone = addr.Phone;
                m.Fax = addr.Fax;
                m.Mobile = addr.Mobile;
                m.EMail = addr.EMail;
                m.EInvoice = addr.EInvoice;
                pcu.AddressList.Add(m);
            }
        }

        List<qPartDetail> pdlist = qPartDetail.GetAllPartDetails(cu.Id);
        if (pdlist != null && pdlist.Count > 0)
        {
            pcu.PartDetailList = new List<PlugPartDetail>();
            foreach (qPartDetail pd in pdlist)
            {
                PlugPartDetail m = new PlugPartDetail();
                qPartDetailType pdt = pd.TypeObj;
                if (pdt != null)
                {
                    m.TypeName = pdt.Name;
                    m.TypeCode = util.bqInt2Int(pdt.Code);
                    if (pdt.DataType != qSystem.NULL) { m.TypeDataType = (PlugPartDetail.DataTypeList)pdt.DataType; }
                }
                m.Text = pd.Text;
                m.IntData = util.bqInt2Int(pd.IntData);
                m.DecimalData = util.bqDecimal2Dec(pd.DecimalData);
                m.MoneyData = util.bqMoney2Dec(pd.MoneyData);
                m.DateData = util.bqDate2Datetime(pd.DateData);
                m.BoolData = pd.BoolData;
                if (pd.DictData != qSystem.NULL)
                {
                    qPartDetailDict pdd = qPartDetailDict.Get(pd.DictData);
                    if (pdd != null)
                    {
                        m.Text = pdd.Text;
                        m.IntData = util.bqInt2Int(pdd.Code);
                    }
                }
                pcu.PartDetailList.Add(m);
            }
        }
        return pcu;
    }

    public static PlugSalesperson FillPlugSalesperson(qSalesperson salesperson)
    {
        if (salesperson == null) { return null; }
        return new PlugSalesperson
        {
            AgentNo = salesperson.AgentNo,
            CellPhone = salesperson.CellPhone,
            EMail = salesperson.EMail,
            ExternalRef = salesperson.ExternalRef,
            Seller = salesperson.Seller,
            SellerNo = salesperson.SellerNo
        };
    }

    public decimal GetExtraInfoDecimal(string name)
    {
        if (name == "o_Price")
        {
            FetchObjectInfo();
            if (o_price != null) { return o_price.getDecimal(); }
        }
        else if (name == "CuTotalFinance")
        {
            if (cust != null)
            {
                qMoney dval = cust.SumTotalEngagementV21();
                if (dval != null) return dval.getDecimal();
            }
        }
        else if (name == "UserOverrideAmount")
        {
            qUserGroup curUg = qSystem.getUser().GetCurrentLimits();
            if (curUg.OverrideAmount != null) { return curUg.OverrideAmount.getDecimal(); }
        }
        else if (name == "CustDebtPercentage")
        {
            if (cust != null && custDebtPercentage != null)
            {
                return custDebtPercentage.getDecimal();
            }
        }
        return PlugConst.dNULL;
    }

    public int GetExtraInfoInt(string name)
    {
        if (name == "o_Periods")
        {
            FetchObjectInfo();
            return o_periods;
        }
        else if (name == "AcAtCat")
        {
            if (account != null)
            {
                if (account.Type == qCase.ctypLoan || account.Type == qCase.ctypHirePurchase ||
                    account.Type == qCase.ctypFinancialLease || account.Type == qCase.ctypHirePurchaseVatInvoice)
                {
                    return 3;
                }
                else if (account.Type == qCase.ctypLease)
                {
                    return 9;
                }
            }
        }
        else if (name == "AgreementCode")
        {
            if (account != null) { return account.AgreementObj.Code; }
        }
        else if (name == "OrganizationCode")
        {
            if (account != null)
            {
                qOrganization org = qOrganization.Get(account.GetOrganization());
                if (org != null) { return org.Code; }
            }
        }
        else if (name == "CuSectorCode")
        {
            if (cust != null)
            {
                qSector sec = qSector.GetWithSequence(cust.Sector);
                if (sec != null) { return sec.LongCode; }
            }
        }
        else if (name == "CuEconomicActivityCode")
        {
            if (cust != null)
            {
                qEconomicActivity ea = qEconomicActivity.Get(cust.Activity);
                if (ea != null) { return ea.Code; }
            }
        }
        else if (name == "CuCustomer")
        {
            if (cust != null) { return cust.V21Customer; }
        }
        else if (name == "CuCaseRole")
        {
            return custCaseRole;
        }
        else if (name != null && name.StartsWith("CV_") && name.Length > 3 && account != null && cust != null)
        {
            int ival = Int32.Parse(name.Substring(3));
            qCaseVariable cv = qCaseVariable.GetSpecific(account.CaseId, ival, cust.Id);
            if (cv != null) { return cv.Ivalue; }
        }
        else if (name == "CaseId")
        {
            if (account != null) { return account.CaseId; }
        }
        else if (name == "DealerNumber")
        {
            if (dealer != null) { return dealer.V21Customer; }
        }
        else if (name == "SellerNumber")
        {
            if (seller != null) { return seller.SellerNo; }
        }
        else if (name == "DealerId")
        {
            if (dealer != null) { return dealer.Id; }
        }
        else if (name == "CuStateCode")
        {
            if (cust != null && cust.StateObj != null) { return cust.StateObj.Code; }
        }
        else if (name == "CuStateUsage")
        {
            if (cust != null && cust.StateObj != null) { return cust.StateObj.Usage; }
        }
        else if (name == "OverrideScoringReasonCode")
        {
            qCreditScoringManReason csmr = qCreditScoringManReason.Get(cs.OverrideReason);
            if (csmr != null && csmr.Code != qSystem.NULL) { return csmr.Code; }
        }
        else if (name == "UserOverrideLevel")
        {
            qUserGroup curUg = qSystem.getUser().GetCurrentLimits();
            if (curUg.OverrideLevel != qSystem.NULL) { return curUg.OverrideLevel; }
        }
        return PlugConst.iNULL;
    }

    public bool GetExtraInfoBool(string name)
    {
        if (name == "ExistingCustomer")
        {
            if (cust != null) { return cust.V21Customer != qSystem.NULL; }
        }
        else if (name == "UpdatePartRelations")
        {
            return UpdatePartRelations;
        }
        else if (name == "CuIsFraudulent")
        {
            return cust != null && cust.IsFraudulent;
        }
        else if (name == "OverrideScoring")
        {
            return cs != null && cs.OverrideScoring;
        }
        else if (name == "VerifyScoring")
        {
            return cs != null && cs.IsVerifyScoring();
        }
        else if (name == "CreateDuplicate")
        {
            return CreateDuplicate.ToSimpleValue();
        }
        else if (name == "UserIsDealer")
        {
            return qSystem.getUser().Dealer != qSystem.NULL;
        }
        return false;
    }

    public DateTime GetExtraInfoDate(string name)
    {
        if (name == "CuEmployedSince")
        {
            if (cust != null && cust.EmployedSince != null) { return cust.EmployedSince.GetDateTime(); }
        }
        else if (name == "CuOpenDate")
        {
            if (cust != null && cust.OpenDate != null)
            {
                return cust.OpenDate.GetDateTime();
            }
        }
        else if (name == "SearchBirthDate")
        {
            if (SearchBirthDate != null) { return SearchBirthDate.GetDateTime(); }
        }
        return PlugConst.dtNULL;
    }

    // Normal functions
    public void SetScoreModel(string smodel)
    {
        cc.SetParam("ScoreModel", smodel);
    }

    public void SetCustomer(qPart cu, int caseRole)
    {
        cust = cu;
        custCaseRole = caseRole;
        custIsMainBuyer = caseRole == qRoles.roCustomer;
    }

    public void SetDebtPercentage(qDecimal pct)
    {
        custDebtPercentage = pct;
    }

    public void setCreditReqNotificationInfo(string PhoneNumberForCreditReqNotification)
    {
        mobileNumber = PhoneNumberForCreditReqNotification;
    }

    public void SetAccount(qCase ac)
    {
        account = ac;
    }

    public void SetCurrentCreditScoring(qCreditScoring cs)
    {
        this.cs = cs;
        this.csSeq = cs.Id;
    }

    public void SetDocXMLData(string xmldata)
    {
        _DocXMLString = xmldata;
    }

    public void SetOrganization(int RequestingOrganization)
    {
        requestingOrganization = RequestingOrganization;
    }

    public void SetExtraSearchInfo(string lastName, string firstName, string externalRef, string searchZip = null, qDate searchBirthDate = null, string searchVatRegNo = null)
    {
        SearchLastName = lastName;
        SearchFirstName = firstName;
        SearchExternalRef = externalRef;
        SearchZip = searchZip;
        SearchBirthDate = searchBirthDate;
        SearchVatRegNo = searchVatRegNo;
    }

    public void SetExtraSearchPNInfo(string personnumber)
    {
        SearchPersonnumber = personnumber;
    }

    public void SetExtraBlackListNotes(string val)
    {
        BlackListNotes = val;
    }

    public void SetCustomerData(string custdata)
    {
        CustData = custdata;
    }

    public qPartAddress GetNewAddress()
    {
        return NewAddress;
    }

    public qPart GetNewCustomer()
    {
        return NewCust;
    }

    public qPart GetNewPrivateCompanyOwner()
    {
        return NewPrivateCompanyOwner;
    }

    private void FetchObjectInfo()
    {
        if (o_infoValid) return;
        o_price = null;
        o_periods = PlugConst.iNULL;
        o_make = null;
        o_model = null;
        o_year = null;
        if (account == null) return;
        qCalculation calc = qCalculation.GetWithCaseId(account.CaseId);
        if (calc != null)
        {
            o_price = calc.Price;
            o_periods = calc.GetDurationInMonths();
        }
        qCaseObject co = qCaseObject.GetMainCaseObject(account.CaseId);
        if (co != null)
        {
            o_make = co.OR.MakeName;
            o_model = co.OR.ModelName;
            if (co.OR.ModelYear != qSystem.NULL)
            {
                o_year = co.OR.ModelYear.ToString();
            }
        }
        o_infoValid = true;
    }

    public void SetParam(string name, string value)
    {
        cc.SetParam(name, value);
    }

    public void SetParam(string name, int value)
    {
        cc.SetParam(name, value);
    }

    public bool GetBool(string name)
    {
        bool rc = cc.GetBool(name);
        BlackListNotes = cc.GetString("Notes");
        return rc;
    }

    public bool InfoPerson(string pnummer)
    {
        PersonNumber = pnummer;
        IndependentScore = false;
        CreditAmount = null;
        G.debug(2, "CC InfoPerson: " + pnummer);
        bool rc = cc.InfoPerson(pnummer);
        if (!rc)
        {
            throw new qBLException(MapCCError(cc.GetLastErrorNumber()), cc.GetLastMessage());
        }
        FetchCCRData();
        FetchCustomerData();
        return rc;
    }

    public bool CreditCheckPerson(string pnummer, decimal amount, decimal ownCapital, string email, string phoneNumber)
    {
        PersonNumber = pnummer;
        IndependentScore = true;
        CreditAmount = new qMoney(amount);
        Email = email;
        this.mobileNumber = phoneNumber;
        G.debug(2, "CC CreditCheckPerson: " + pnummer);
        bool rc = cc.CreditCheckPerson(pnummer, amount, ownCapital);
        if (!rc)
        {
            throw new qBLException(MapCCError(cc.GetLastErrorNumber()), cc.GetLastMessage());
        }
        FetchCCRData();
        FetchCustomerData();
        return rc;
    }

    public bool CreditCheckPersonWithErrorCCR(string pnummer, decimal amount, decimal ownCapital, int csId)
    {
        PersonNumber = pnummer;
        IndependentScore = true;
        CreditAmount = new qMoney(amount);
        bool rc = false;
        try
        {
            G.debug(2, "CC CreditCheckPerson: " + pnummer);
            rc = cc.CreditCheckPerson(pnummer, amount, ownCapital);
            if (!rc)
            {
                MakeErrorCCR(csId);
            }
        }
        catch (Exception ex)
        {
            MakeErrorCCR(csId, ex.Message + ":" + ex.StackTrace);
        }
        if (rc)
        {
            FetchCCRData();
            FetchCustomerData();
        }
        return rc;
    }

    public bool InfoCompany(string organizationNumber)
    {
        PersonNumber = organizationNumber;
        IndependentScore = false;
        CreditAmount = null;
        G.debug(2, "CC InfoCompany: " + organizationNumber);
        bool rc = cc.InfoCompany(organizationNumber);
        if (!rc)
        {
            throw new qBLException(MapCCError(cc.GetLastErrorNumber()), cc.GetLastMessage());
        }
        FetchCCRData();
        FetchCustomerData();
        return rc;
    }

    public bool CreditCheckCompany(string organizationNumber, decimal amount, decimal ownCapital)
    {
        PersonNumber = organizationNumber;
        IndependentScore = true;
        CreditAmount = new qMoney(amount);
        G.debug(2, "CC CreditCheckCompany: " + organizationNumber);
        bool rc = cc.CreditCheckCompany(organizationNumber, amount, ownCapital);
        if (!rc)
        {
            throw new qBLException(MapCCError(cc.GetLastErrorNumber()), cc.GetLastMessage());
        }
        FetchCCRData();
        FetchCustomerData();
        return rc;
    }

    public bool CreditCheckCompanyWithErrorCCR(string organizationNumber, decimal amount, decimal ownCapital, int csId)
    {
        PersonNumber = organizationNumber;
        IndependentScore = true;
        CreditAmount = new qMoney(amount);
        CallStart = DateTime.Now;
        bool rc = false;
        try
        {
            G.debug(2, "CC CreditCheckCompany: " + organizationNumber);
            rc = cc.CreditCheckCompany(organizationNumber, amount, ownCapital);
            if (!rc)
            {
                MakeErrorCCR(csId);
            }
        }
        catch (Exception ex)
        {
            MakeErrorCCR(csId, ex.Message + ":" + ex.StackTrace);
        }
        if (rc)
        {
            FetchCCRData();
            FetchCustomerData();
        }
        return rc;
    }

    public bool SearchObject(RSB rs)
    {
        DataSet ds = cc.SearchObject();
        if (ds == null)
        {
            throw new qBLException(MapCCError(cc.GetLastErrorNumber()), cc.GetLastMessage());
        }
        DataTable dt = ds.Tables["resultset"];
        if (dt == null) { throw new qBLException(ErrCodes.E_INTERNAL_ERROR_1, "missing table from SearchObject"); }
        string colDesc = "Externalref|Personnumber|LastName|FirstName|Address1|Zip|City|Country|PC|BirthDate%d";
        rs.putTableStart("resultset", null, colDesc);
        foreach (DataRow dr in dt.Rows)
        {
            rs.putTableCell(util.DRCellString(dr, "Externalref"));
            rs.putTableCell(util.DRCellString(dr, "Personnumber"));
            rs.putTableCell(util.DRCellString(dr, "LastName"));
            rs.putTableCell(util.DRCellString(dr, "FirstName"));
            rs.putTableCell(util.DRCellString(dr, "Address1"));
            rs.putTableCell(util.DRCellString(dr, "Zip"));
            rs.putTableCell(util.DRCellString(dr, "City"));
            rs.putTableCell(util.DRCellString(dr, "Country"));
            rs.putTableCell(util.DRCellString(dr, "PC"));
            rs.putTableCell(util.DRCellDate(dr, "BirthDate"));
            rs.putTableEndRow();
        }
        rs.putTableEnd();
        return true;
    }

    private int MapCCError(PlugConst.ErrNumber err)
    {
        int ecode = ErrCodes.E_GENERIC_ERROR;
        switch (err)
        {
            case PlugConst.ErrNumber.COMM_ERR: ecode = ErrCodes.E_CCP_COMM_ERROR; break;
            case PlugConst.ErrNumber.CONFIG_ERROR: ecode = ErrCodes.E_CCP_CONFIG_ERROR; break;
            case PlugConst.ErrNumber.DATA_ERROR: ecode = ErrCodes.E_CCP_DATA_ERROR; break;
            case PlugConst.ErrNumber.ERROR_AT_CC: ecode = ErrCodes.E_CCP_ERROR_AT_CC; break;
            case PlugConst.ErrNumber.LOGIN_ERROR: ecode = ErrCodes.E_CCP_LOGIN_ERROR; break;
            case PlugConst.ErrNumber.NOT_FOUND: ecode = ErrCodes.E_CCP_NOT_FOUND; break;
            case PlugConst.ErrNumber.UNKNOWN_ERROR: ecode = ErrCodes.E_CCP_UNKNOWN_ERROR; break;
            case PlugConst.ErrNumber.EXTERNAL_MSG: ecode = ErrCodes.E_CCP_EXTERNAL_MSG; break;
        }
        return ecode;
    }

    private string MapCCError2Text(PlugConst.ErrNumber err)
    {
        string etext = "plugin failed";
        switch (err)
        {
            case PlugConst.ErrNumber.COMM_ERR: etext = "communication error"; break;
            case PlugConst.ErrNumber.CONFIG_ERROR: etext = "configuration error"; break;
            case PlugConst.ErrNumber.DATA_ERROR: etext = "data error"; break;
            case PlugConst.ErrNumber.ERROR_AT_CC: etext = "failed at remote server"; break;
            case PlugConst.ErrNumber.LOGIN_ERROR: etext = "login error"; break;
            case PlugConst.ErrNumber.NOT_FOUND: etext = "Not Found"; break;
            case PlugConst.ErrNumber.UNKNOWN_ERROR: etext = "unknown error"; break;
        }
        return etext;
    }

    public void MakeErrorCCR(int csId)
    {
        string etext = MapCCError2Text(cc.GetLastErrorNumber());
        string lastmessage = cc.GetLastMessage();
        string notes = etext + ":" + lastmessage;
        MakeErrorCCR(csId, notes);
    }

    public void MakeErrorCCR(int csId, string notes)
    {
        ccr = new qCreditReport();
        if (CallStart != null)
        {
            ccr.TimeUsed = util.TimeSpan2TotalMilliseconds(DateTime.Now - CallStart.Value);
        }
        if (String.IsNullOrEmpty(notes))
        {
            notes = " Plugin Failed";
        }
        ccr.Module = module.Sequence;
        if (cust != null)
        {
            ccr.Part = cust.Id;
        }
        ccr.Officer = qSystem.getUser().Code;
        ccr.CreditScoring = csId;
        ccr.Decision = qCreditScoring.CS_CONTROL;
        ccr.Notes = notes;
        ccr.MakeNew();
        G.debug(0, "Plugin " + module.Name + " failed: " + notes);
    }

    public void SaveInfo(int csId)
    {
        if (cust != null)
        {
            ccr.Part = cust.Id;
            ccr.InfoText = String.Format("{0}, {1}", cust.OrgPerNr, cust.Name);
        }
        ccr.CreditScoring = csId;
        ccr.MakeNew();
        if (cust != null)
        {
            for (int i = 0; i < 3; i++)
            {
                if (!FetchSaveTaxInfo(i)) break;
            }
            CopyManualFKInfo(ccr);
            for (int i = 0; i < 3; i++)
            {
                if (!FetchSaveFKInfo(i)) break;
            }
            FetchAddressList();
        }
        FetchSaveSignatories();
        FetchSaveRelations();
        FetchSaveDuplicateHits();
        FetchSaveAuthorizationList();
        FetchSaveActivityList();
        FetchSaveCaseVariableList();
        FetchSaveDebtInsuranceList();
        FetchSavePayoutList();
        FetchSaveCaseDocumentList();
        FetchSplitCaseInfo();
        SaveCSLInfo();
        FetchSaveCustomerUpdateList();

        byte[] raw_data;
        string raw_file_name = cc.GetRawData(out raw_data);
        if (raw_file_name != null)
        {
            qDocData dda = new qDocData();
            if (account != null) { dda.Case = account.CaseId; }
            dda.Name = raw_file_name;
            dda.Usage = qDocData.dduCCRawData;
            dda.Reference = ccr.Sequence;
            qDocData.insertDocumentData(dda, raw_data);
            ccr.RawReport = dda.Sequence;
            ccr.Update();
        }
        string formated_file_name = cc.GetFormatedData(out raw_data);
        if (formated_file_name != null)
        {
            qDocData dda = new qDocData();
            if (account != null) { dda.Case = account.CaseId; }
            dda.Name = formated_file_name;
            dda.Usage = qDocData.dduCCFormatedData;
            dda.Reference = ccr.Sequence;
            qDocData.insertDocumentData(dda, raw_data);
            ccr.FormatedReport = dda.Sequence;
            ccr.Update();
        }
        int wgcode = cc.GetInt("WorkGroupCode");
        if (wgcode != qSystem.NULL)
        {
            qWorkGroup wg = qWorkGroup.GetWithCode(wgcode);
            if (wg != null)
            {
                account.SetWorkgroup(wg, true, true, "from plugin", module.Name);
            }
            else
            {
                G.debug(0, "WorkGroupCode=" + wgcode.ToString() + " not found");
            }
        }
        if (cc.GetBool("TriggerArchiving")) { TriggerArchiving = true; }
        if (CaseScore)
        {
            UpdateExternalRef2();
            string sref = cc.GetString("ExternalSystemRef");
            if (!string.IsNullOrEmpty(sref))
            {
                account.ExternalSystemRef = sref;
                account.Update();
            }
            sref = cc.GetString("ExternalRef2");
            if (!string.IsNullOrEmpty(sref))
            {
                account.ExternalRef2 = sref;
                account.Update();
            }
            decimal initialdepotvalue = cc.GetDecimal("IntialDepotValue");
            if (initialdepotvalue != Banqsoft.PlugIn.PlugConst.dNULL)
            {
                qMoney depotValue = new qMoney(initialdepotvalue, 2);
                qCaseObject co = qCaseObject.GetMainCaseObject(account.CaseId);
                if (co != null && co.OR != null)
                {
                    co.OR.AssessedValueStart = depotValue;
                    co.OR.Update();
                    co.AssessStartMan = true;
                    co.Update();
                }
            }
        }
        else
        {
            UpdateManual();
        }
    }

    public void UpdateExternalRef2()
    {
        foreach (qExternalRef exref in qExternalRef.GetList(account.CaseId))
        {
            if (string.IsNullOrEmpty(exref.Ref1)) { continue; }
            string ref2 = cc.GetString("EXTERNAL_REF1_" + exref.Ref1);
            if (string.IsNullOrEmpty(ref2)) { continue; }
            exref.Ref2 = ref2;
            exref.Update();
        }
    }

    public void UpdateManual()
    {
        if (cust == null) { return; }
        string partRating = null;
        string partScore = null;
        if (normRateLine != null)
        {
            partRating = normRateLine.Value;
        }
        else
        {
            partRating = ccr.Rating;
        }
        if (normScoreLine != null)
        {
            partScore = normScoreLine.Value;
        }
        else
        {
            partScore = ccr.Score;
        }
        if (partScore == null && partRating == null) { return; }
        cust.UpdateCreateManual(partRating, partScore);
    }

    public void GetInfo(RSB rs)
    {
        rs.put("OkScore", ccr.Decision == "A");
        rs.put("CreditDecision", ccr.Decision);
        rs.put("Score", ccr.Score);
        rs.put("ScoreNotes", ccr.Notes);
        rs.put("Rating", ccr.Rating);
        rs.put("PaymentRemarks", ccr.PayRemarks);
        rs.put("CompanyType", ccr.CompanyType);
        if (NewCust != null)
        {
            rs.put("FirstName", NewCust.FirstName);
            rs.put("LastName", NewCust.OrgLastName);
            rs.put("Sex", NewCust.Sex);
            if (NewAddress != null)
            {
                rs.put("Address1", NewAddress.Address1);
                rs.put("City", NewAddress.City);
                rs.put("Zip", NewAddress.Zip);
                rs.put("Country", NewAddress.Country);
            }
        }
        if (ccr.Sequence != qSystem.NULL)
        {
            rs.put("CreditReport", ccr.Sequence);
        }
    }

    public void GetAddressList(RSB rs)
    {
        if (RawAddressList == null) { return; }
        try
        {
            XmlTextReader xmlreader = new XmlTextReader(new StringReader(RawAddressList));
            xmlreader.WhitespaceHandling = WhitespaceHandling.None;
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(xmlreader);
            XmlNode al = xmlDoc.SelectSingleNode("ADDRESSLIST");
            if (al != null)
            {
                rs.putTableStart("addresslist", null, "Name|Address1|Zip|City");
                XmlNodeList childs = al.ChildNodes;
                foreach (XmlNode n in childs)
                {
                    string sval = null;
                    XmlNode xnode = n.SelectSingleNode("NAME");
                    if (xnode != null) { sval = xnode.InnerText; }
                    if (String.IsNullOrEmpty(sval)) { sval = null; }
                    rs.putTableCell(sval);

                    xnode = n.SelectSingleNode("ADDRESS1");
                    if (xnode != null) { sval = xnode.InnerText; }
                    if (String.IsNullOrEmpty(sval)) { sval = null; }
                    rs.putTableCell(sval);

                    xnode = n.SelectSingleNode("ZIP");
                    if (xnode != null) { sval = xnode.InnerText; }
                    if (String.IsNullOrEmpty(sval)) { sval = null; }
                    rs.putTableCell(sval);

                    xnode = n.SelectSingleNode("CITY");
                    if (xnode != null) { sval = xnode.InnerText; }
                    if (String.IsNullOrEmpty(sval)) { sval = null; }
                    rs.putTableCell(sval);

                    rs.putTableEndRow();
                }
                rs.putTableEnd();
            }
        }
        catch (Exception exp)
        {
            throw new Exception("Unable to parse adresslist xml", exp);
        }
    }

    public void GetSignatoryList(RSB rs)
    {
        if (cust == null) { return; }
        List<qPartSignatory> list = qPartSignatory.GetList(cust.Id);
        if (list == null || list.Count <= 0) { return; }
        rs.putTableStart("SignatoryList", null, "Name|Id|Level");
        foreach (qPartSignatory ps in list)
        {
            rs.putTableCell(ps.Name);
            rs.putTableCell(ps.PerNo);
            rs.putTableCell(qPartSignatory.MapAuthLevelUsageName(ps.AuthLevel));
            rs.putTableEndRow();
        }
        rs.putTableEnd();
    }

    private void FetchCCRData()
    {
        ccr = new qCreditReport();
        ccr.Module = module.Sequence;
        if (CallStart != null)
        {
            ccr.TimeUsed = util.TimeSpan2TotalMilliseconds(DateTime.Now - CallStart.Value);
        }
        ccr.Officer = qSystem.getUser().Code;
        ccr.IndependentScore = IndependentScore;
        bool ScorePerOrganization = qSystem.getParamValues().getBoolean("PreView", "ScorePerOrganization", false);
        if (ScorePerOrganization)
        {
            if (account != null)
            {
                ccr.Organization = account.GetOrganization();
            }
            else if (requestingOrganization != qSystem.NULL)
            {
                ccr.Organization = requestingOrganization;
            }
        }
        ccr.CreditAmount = CreditAmount;
        ccr.Decision = cc.GetString("Decision");
        ccr.Score = cc.GetString("Score");
        ccr.Rating = cc.GetString("Rating");
        ccr.PayRemarks = cc.GetInt("PayRemarks");
        ccr.PayRemarks1 = cc.GetString("PayRemarks1");
        ccr.PayRemarks2 = cc.GetString("PayRemarks2");
        ccr.PayRemarks3 = cc.GetString("PayRemarks3");
        ccr.RealEstate = cc.GetString("RealEstate");
        ccr.RiscClass = cc.GetInt("RiscClass");
        ccr.Business1 = cc.GetString("Business1");
        ccr.Business2 = cc.GetString("Business2");
        ccr.Business3 = cc.GetString("Business3");
        ccr.ScoringSource = cc.Info();
        ccr.ExtraId = cc.GetString("ExtraId");
        ccr.CapitalProfitRate = MkCCDecimal(cc.GetDecimal("CapitalProfitRate"));
        ccr.CompanyType = cc.GetString("CompanyType");
        ccr.DateInBr = cc.GetString("DateInBr");
        DateTime regdate = cc.GetDate("RegistrationDate");
        if (regdate != qSystem.dtNULL)
        {
            ccr.RegistrationDate = new qDate(regdate);
        }
        if (ccr.RegistrationDate == null && ccr.DateInBr != null)
        {
            try
            {
                ccr.RegistrationDate = qDate.convertToDate(ccr.DateInBr, "Y4MD");
            }
            catch (Exception) { }
        }
        ccr.DebtRatio1 = MkCCDecimal(cc.GetDecimal("DebtRatio1"));
        ccr.DebtRatio2 = MkCCDecimal(cc.GetDecimal("DebtRatio2"));
        ccr.Leader = cc.GetString("Leader");
        ccr.MarketValue = MkCCMoney(cc.GetDecimal("MarketValue"));
        ccr.MarketValueRate = MkCCDecimal(cc.GetDecimal("MarketValueRate"));
        ccr.Nace = cc.GetString("Nace");
        ccr.Notes = cc.GetString("Notes");
        ccr.PayRemarksVal = MkCCMoney(cc.GetDecimal("PayRemarksVal"));
        ccr.UpsaleAmount = MkCCMoney(cc.GetDecimal("Upsale"));
        ccr.DownsaleAmount = MkCCMoney(cc.GetDecimal("Downsale"));
        ccr.ExtCollateralMargin = MkCCDecimal(cc.GetDecimal("CollateralMargin"));
        ccr.TotCustPrtfl = MkCCMoney(cc.GetDecimal("TotCustPrtfl"));
        ccr.NewInterestRate = MkCCDecimal(cc.GetDecimal("NewInterestRate"));
        ccr.NewCollateralMargin = MkCCDecimal(cc.GetDecimal("NewCollateralMargin"));
        ccr.NewPayoutAmount = MkCCMoney(cc.GetDecimal("NewPayoutAmount"));
        ccr.NewCreditLimit = MkCCMoney(cc.GetDecimal("NewCreditLimit"));
        ccr.NewInvestedAmount = MkCCMoney(cc.GetDecimal("NewInvestedAmount"));
        ccr.NewAdminFee = MkCCMoney(cc.GetDecimal("NewAdminFee"));
        ccr.NewDocumentFee = MkCCMoney(cc.GetDecimal("NewDocumentFee"));
        ccr.NewInvoiceFee = MkCCMoney(cc.GetDecimal("NewInvoiceFee"));
        ccr.NewDuration = MkCCInt(cc.GetInt("NewDuration"));
        ccr.NewStartDate = MkCCDateTime(cc.GetDate("NewStartDate"));

        // get scoring lines and change main decision if needed
        csLines = new ArrayList();
        if (!String.IsNullOrEmpty(ccr.Decision))
        {
            qCreditScoringLine csl = qCreditScoringRule.MakeLine(ccr.Module, "DECISION", ccr.Decision);
            if (csl != null)
            {
                csLines.Add(csl);
                ccr.Decision = null; // let the score line summation decide the decision
            }
        }
        for (int idx = 0; idx < 200; ++idx)
        {
            string tag_value;
            string tag = cc.GetSLInfo(idx, out tag_value);
            if (tag == null) break;
            G.debug(4, "SLI :" + tag + ":" + tag_value);
            qCreditScoringLine csl = qCreditScoringRule.MakeLine(ccr.Module, tag, tag_value);
            if (csl != null)
            {
                csLines.Add(csl);
            }
        }

        // Normalize and make new line in credit_scoring_line
        string pluginType = module.PluginType;
        string key = null;
        string cslValue = null;
        normScoreLine = null;
        normRateLine = null;

        // Find plugin key in credit_scoring_reason
        foreach (qCreditScoringLine csLine in csLines)
        {
            key = qCreditScoringReason.Get(csLine.CreditScoringReason).RuleKey;
            cslValue = csLine.Value;

            List<qCreditValueNorm> creditValueNorm = qCreditValueNorm.GetRuleList(pluginType, key);
            foreach (qCreditValueNorm cvn in creditValueNorm)
            {
                bool makeLine = false;
                if (cvn.LabelIn != null)
                {
                    if (cslValue == cvn.LabelIn)
                    {
                        cslValue = cvn.LabelOut;
                        makeLine = true;
                    }
                }
                else
                {
                    if (util.isNumber(cslValue))
                    {
                        int val = util.toSInt(cslValue);
                        if (cvn.ValueFrom <= val && val <= cvn.ValueTo)
                        {
                            cslValue = cvn.LabelOut;
                            makeLine = true;
                        }
                    }
                }
                if (makeLine == true)
                {
                    string ruleKey = null;
                    if (cvn.Usage == qCreditValueNorm.cvnuScoreNorm)
                    {
                        ruleKey = qCreditValueNorm.CSL_SCORE_NORM;
                        if (cvn.UpdateCr)
                        {
                            ccr.Score = cslValue;
                        }
                    }
                    else
                    {
                        ruleKey = qCreditValueNorm.CSL_RATING_NORM;
                        if (cvn.UpdateCr)
                        {
                            ccr.Rating = cslValue;
                        }
                    }
                    qCreditScoringLine csl = qCreditScoringRule.MakeLine(ccr.Module, ruleKey, cslValue);
                    if (cvn.Usage == qCreditValueNorm.cvnuScoreNorm)
                    {
                        normScoreLine = csl;
                    }
                    else
                    {
                        normRateLine = csl;
                    }
                    break;
                }
            }
        }
        if (normScoreLine != null) { csLines.Add(normScoreLine); }
        if (normRateLine != null) { csLines.Add(normRateLine); }

        // calculate any overriding sub decision
        string result = null;
        foreach (qCreditScoringLine csLine in csLines)
        {
            if (!csLine.UseOutcome) continue;
            if (csLine.Outcome == qCreditScoring.CS_REJECTED)
            {
                result = qCreditScoring.CS_REJECTED;
                break;
            }
            else if (csLine.Outcome == qCreditScoring.CS_CONTROL && result != qCreditScoring.CS_REJECTED)
            {
                result = qCreditScoring.CS_CONTROL;
            }
            else if (csLine.Outcome == qCreditScoring.CS_APPROVED && result == null)
            {
                result = qCreditScoring.CS_APPROVED;
            }
        }
        if (result != null) { ccr.Decision = result; }
    }

    private void FetchCustomerData()
    {
        bool strictFetch = false;
        if (qSystem.getParamValues().getBoolean("PreView", "StrictMatchingOnCustFetch", false))
        {
            strictFetch = true;
        }

        string sVal = cc.GetString("PartRelations");
        if (sVal != null)
        {
            PlugPartRelations = JsonConvert.DeserializeObject<List<PlugRelationListNode>>(sVal);
            PartRelationList = qPartRelation.ConvertToRelationList(PlugPartRelations);
        }
        sVal = cc.GetString("KYCList");
        if (sVal != null)
        {
            PlugPartKYCList = JsonConvert.DeserializeObject<List<PlugKYCListNode>>(sVal);
        }
        sVal = cc.GetString("DuplicateHitList");
        if (sVal != null)
        {
            PlugPartDuplicateHitList = JsonConvert.DeserializeObject<List<PlugDuplicateHitListNode>>(sVal);
        }
        sVal = cc.GetString("DebtRegisterList");
        if (sVal != null)
        {
            PlugDebtRegisterList = JsonConvert.DeserializeObject<List<PlugDebtRegisterListNode>>(sVal);
        }

        string s = cc.GetString("LastName");
        if (s == null || s.Length <= 0)
        {
            NewCust = null;
            NewAddress = null;
            return;
        }
        NewCust = new qPart();
        NewCust.OrgLastName = s;
        NewCust.FirstName = cc.GetString("FirstName");
        NewCust.OrgPerNr = PersonNumber;

        string NewOrgPerNO = cc.GetString("NewOrgPerNO");
        if (!String.IsNullOrEmpty(NewOrgPerNO)) { NewCust.OrgPerNr = NewOrgPerNO; }
        string NewExternalRef = cc.GetString("NewExternalRef");
        if (!String.IsNullOrEmpty(NewExternalRef)) { NewCust.ExternalRef = NewExternalRef; }

        s = cc.GetString("Sex");
        if (s != null && s.Length > 0)
        {
            NewCust.Sex = s[0];
        }

        DateTime birthDate = cc.GetDate("BirthDate");
        if (birthDate != vRS.dtNULL)
        {
            NewCust.BirthDate = util.date2date(birthDate);
        }

        s = cc.GetString("SubsidiaryNo");
        if (!string.IsNullOrWhiteSpace(s))
        {
            NewCust.SubsidiaryNo = s;
        }

        s = cc.GetString("Sector");
        if (s != null)
        {
            qSector se = qSector.FindSectorWithLabel(s);
            if (se != null)
            {
                NewCust.Sector = se.Sequence;
            }
            else
            {
                ThrowNoMatchError("Sector from external not found: " + s, strictFetch);
            }
        }

        s = cc.GetString("Nace");
        string naceLabel = cc.GetString("NaceLabel");
        if (s != null && util.isNumber(s))
        {
            qEconomicActivity ea = qEconomicActivity.FindWithNaceCode(s);
            if (ea != null)
            {
                NewCust.Activity = ea.Code;
            }
            else if (naceLabel.IsNullOrWhiteSpace())
            {
                ThrowNoMatchError("NACE from external not found: " + s, strictFetch);
            }
        }
        if (NewCust.Activity == vRS.iNULL && naceLabel != null)
        {
            qEconomicActivity ea = qEconomicActivity.GetWithLabel(naceLabel);
            if (ea != null)
            {
                NewCust.Activity = ea.Code;
            }
            else
            {
                ThrowNoMatchError("NACE from external not found: " + naceLabel, strictFetch);
            }
        }

        UpdatePartClassifications = cc.GetString("UpdatePartClassifications") == "1";
        NewCust.PartVars = qPartDetail.ParsePluginPartVarXML(cc.GetString("PartVarList"), strictFetch);
        UpdatePartVars = cc.GetString("UpdatePartVars") == "1";
        NewCust.PartCreateAddressList = qPartAddress.ParsePluginPartAddressList(cc.GetString("CreateAddressList"), strictFetch);

        if (PartRelationList != null && PartRelationList.Count > 0)
        {
            NewCust.PartRelationList = PartRelationList;
        }

        NewCust.PartnerShip = cc.GetInt("Partnership");
        NewCust.CreateAsDealer = cc.GetBool("CreateAsDealer");
        NewCust.VatRegNo = cc.GetString("VatRegNo");

        string noAds = cc.GetString("NoAds");
        if (noAds != null)
        {
            NewCust.NoAds = Convert.ToBoolean(noAds);
        }

        string CountryCode = cc.GetString("CountryCharCode");
        if (CountryCode != null)
        {
            qCountry country = qCountry.Get(CountryCode);
            if (country != null)
            {
                NewCust.CountryCode = country.Sequence;
            }
            else
            {
                ThrowNoMatchError("Country char code from external not found: " + CountryCode, strictFetch);
            }
        }

        string LangCharChode = cc.GetString("LangCharCode");
        if (LangCharChode != null)
        {
            qLang la = qLang.Get(LangCharChode);
            if (la != null)
            {
                NewCust.Language = la.Sequence;
            }
            else
            {
                ThrowNoMatchError("Language char code from external not found: " + LangCharChode, strictFetch);
            }
        }

        string language = cc.GetString("Language");
        if (language != null)
        {
            qLang lang = qLang.Get(language);
            if (lang != null)
            {
                NewCust.Language = lang.Sequence;
            }
            else
            {
                ThrowNoMatchError("Language from external not found: " + language, strictFetch);
            }
        }

        string confidential = cc.GetString("Confidential");
        if (confidential != null)
        {
            bool conf = false;
            if (confidential == "0")
            {
                conf = false;
            }
            else if (confidential == "1")
            {
                conf = true;
            }
            else
            {
                try { conf = Convert.ToBoolean(confidential); }
                catch (Exception) { conf = false; }
            }
            NewCust.Confidential = conf ? 1 : 0;
        }

        string state = cc.GetString("CustomerState");
        if (state != null)
        {
            qPartState objState = qPartState.GetWithText(state);
            if (objState != null)
            {
                NewCust.State = objState.Code;
            }
            else
            {
                ThrowNoMatchError("Customerstate from external not found: " + state, strictFetch);
            }
        }

        NewAddress = null;
        string address1 = cc.GetString("Address1");
        string address2 = cc.GetString("Address2");
        string address3 = cc.GetString("Address3");
        string zip = cc.GetString("Zip");
        string city = cc.GetString("City");
        if (!String.IsNullOrEmpty(address1) || !String.IsNullOrEmpty(address2) || !String.IsNullOrEmpty(address3) || !String.IsNullOrEmpty(zip) || !String.IsNullOrEmpty(city))
        {
            NewAddress = new qPartAddress();
            NewAddress.Address1 = address1;
            NewAddress.Address2 = address2;
            NewAddress.Address3 = address3;
            NewAddress.Zip = zip;
            NewAddress.City = city;
            NewAddress.EMail = cc.GetString("EMail");
            NewAddress.Phone = cc.GetString("Phone");
            NewAddress.Mobile = cc.GetString("Mobile");
            NewAddress.Fax = cc.GetString("Fax");
            NewAddress.Name = cc.GetString("AddressName");
            NewAddress.County = cc.GetString("County");
            string sval = cc.GetString("Country");
            if (sval != null)
            {
                qCountry cou = qCountry.GetWithName(sval);
                if (cou != null)
                {
                    NewAddress.Country = cou.Name;
                    NewAddress.CountryCode = (short)cou.V21Sequence;
                }
                else
                {
                    ThrowNoMatchError("Country for address from external not found : " + NewAddress.Address1, strictFetch);
                }
            }
            DateTime expDate = cc.GetDate("ExpireDate");
            if (expDate != vRS.dtNULL)
            {
                NewAddress.ExpireDate = new qDate(expDate);
            }
            sval = cc.GetString("CountryCharCode");
            if (sval != null)
            {
                qCountry cou = qCountry.Get(sval);
                if (cou != null)
                {
                    NewAddress.CountryCode = (short)cou.V21Sequence;
                    if (NewAddress.Country == null)
                    {
                        NewAddress.Country = cou.Name;
                    }
                }
                else
                {
                    ThrowNoMatchError("Country char code for address from external not found : " + NewAddress.Address1, strictFetch);
                }
            }
        }
        fetchCompanyOwnerData(cc);
    }

    private void fetchCompanyOwnerData(IBqCC cc)
    {
        if (cc == null) { return; }
        string s = cc.GetString("PrivateCompanyOwnerLastName");
        if (s.IsNullOrWhiteSpace())
        {
            NewPrivateCompanyOwner = null;
            return;
        }
        NewPrivateCompanyOwner = new qPart();
        NewPrivateCompanyOwner.OrgLastName = s;
        NewPrivateCompanyOwner.FirstName = cc.GetString("PrivateCompanyOwnerFirstName");
        DateTime dVal = cc.GetDate("PrivateCompanyOwnerBirthDate");
        if (dVal != vRS.dtNULL)
        {
            NewPrivateCompanyOwner.BirthDate = new qDate(dVal);
        }
        NewPrivateCompanyOwner.OrgPerNr = cc.GetString("PrivateCompanyOrganizationPersonNumber");
        NewPrivateCompanyOwner.SearchExternalReference = cc.GetString("PrivateCompanyExternalReference");
        if (NewPrivateCompanyOwner.SearchExternalReference.IsNullOrWhiteSpace() && !NewPrivateCompanyOwner.OrgPerNr.IsNullOrWhiteSpace())
        {
            if (!qPart.CheckCustId(NewPrivateCompanyOwner.OrgPerNr))
            {
                NewPrivateCompanyOwner.SearchExternalReference = NewPrivateCompanyOwner.OrgPerNr;
            }
        }
    }

    private void ThrowNoMatchError(string errormessage, bool strictFetch)
    {
        if (strictFetch)
        {
            throw new qBLException(ErrCodes.E_INTERNAL_ERROR_1, errormessage + ". Update/Fetch aborted");
        }
        else
        {
            G.debug(0, errormessage);
        }
    }

    private void FetchSaveSignatories()
    {
        List<qPartSignatory> signList = qPartSignatory.getSignatoriesPluginXML(cc.GetString("Signatories"));
        if (signList == null)
        {
            signList = cc.GetString("PartSignatories")?.ConvertFromJson<List<PlugPartSignatory>>()?.Select(signatory => new qPartSignatory
            {
                AuthLevel = qPartSignatory.MapAuthLevelUsage(signatory.AuthLevel),
                AuthorizationCode = signatory.AuthorizationCode,
                AuthorizationName = signatory.AuthorizationName,
                Automatic = signatory.Automatic.GetValueOrDefault(true),
                BirthDate = signatory.BirthDate.ToQDate(),
                EMail = signatory.EMail,
                FirstName = signatory.FirstName,
                Group = signatory.Group.ToSimpleValue(),
                Info = signatory.Info,
                LastName = signatory.LastName,
                Mandatory = signatory.Mandatory.GetValueOrDefault(),
                Name = signatory.Name ?? qPart.MakeName(signatory.LastName, signatory.FirstName),
                PerNo = signatory.PerNo,
                Phone = signatory.Phone,
                RoleCode = signatory.RoleCode.ToSimpleValue(),
                RoleName = signatory.RoleName,
                Type = (int)(signatory.Type ?? qPartSignatory.TypeEnum.Signatar),
                UsedWhen = signatory.UsedWhen.ToSimpleValue()
            }).ToList();
        }

        if (signList != null)
        {
            qPart sigPart = cust;
            if (sigPart == null) { sigPart = CaseScoreMainCustomer; }
            if (sigPart != null)
            {
                if (!qPartSignatory.PartSaveAutomaticSignatarList(sigPart, signList)) { G.debug(0, "Unable to save signatoryList"); }
            }

            foreach (qPartSignatory m in signList)
            {
                qCreditRelations crel = new qCreditRelations();
                crel.CreditReport = ccr.Sequence;
                crel.Type = qCreditRelations.creltSignatar; // fixed: signatory relation type
                crel.LastName = m.LastName;
                crel.FirstName = m.FirstName;
                crel.Ssn = m.PerNo;
                crel.BirthDate = m.BirthDate;
                crel.RoleCode = m.RoleCode;
                crel.RoleName = m.RoleName;
                crel.Info = m.Info;
                if (m.AuthLevel != qSystem.sNULL) { crel.AuthLevel = m.AuthLevel; }
                crel.AuthorizationCode = m.AuthorizationCode;
                crel.AuthorizationName = m.AuthorizationName;
                crel.Group = m.Group;
                crel.Mandatory = m.Mandatory;
                crel.MakeNew();
            }
        }
    }

    public void FetchSaveSignatories(qPart sigPart)
    {
        var signList = qPartSignatory.getSignatoriesPluginXML(cc.GetString("Signatories"));
        if (signList == null)
        {
            signList = cc.GetString("PartSignatories")?.ConvertFromJson<List<PlugPartSignatory>>()
                ?.Select(signatory => MapPluginPartSignatory(signatory)).ToList();
        }
        if (signList == null || sigPart == null) { return; }
        if (!qPartSignatory.PartSaveAutomaticSignatarList(sigPart, signList))
        {
            G.debug(0, "Unable to save signatory list");
        }
    }

    private static qPartSignatory MapPluginPartSignatory(PlugPartSignatory signatory)
    {
        return new qPartSignatory
        {
            AuthLevel = qPartSignatory.MapAuthLevelUsage(signatory.AuthLevel),
            AuthorizationCode = signatory.AuthorizationCode,
            AuthorizationName = signatory.AuthorizationName,
            Automatic = signatory.Automatic.GetValueOrDefault(true),
            BirthDate = signatory.BirthDate.ToQDate(),
            EMail = signatory.EMail,
            FirstName = signatory.FirstName,
            Group = signatory.Group.ToSimpleValue(),
            Info = signatory.Info,
            LastName = signatory.LastName,
            Mandatory = signatory.Mandatory.GetValueOrDefault(),
            Name = signatory.Name ?? qPart.MakeName(signatory.LastName, signatory.FirstName),
            PerNo = signatory.PerNo,
            Phone = signatory.Phone,
            RoleCode = signatory.RoleCode.ToSimpleValue(),
            RoleName = signatory.RoleName,
            Type = (int)(signatory.Type ?? qPartSignatory.TypeEnum.Signatar),
            UsedWhen = signatory.UsedWhen.ToSimpleValue()
        };
    }

    private void FetchSaveAuthorizationList()
    {
        List<qPartSignatory> partAuthList = new List<qPartSignatory>();
        string sval = cc.GetString("AuthorizationList");
        if (sval != null)
        {
            List<PlugAuthorizationListNode> plugList = JsonConvert.DeserializeObject<List<PlugAuthorizationListNode>>(sval);
            foreach (PlugAuthorizationListNode m in plugList)
            {
                qCreditRelations crel = new qCreditRelations();
                crel.CreditReport = ccr.Sequence;
                crel.Type = m.Type == 1 ? qCreditRelations.creltAuthorization : qCreditRelations.creltProcurement;
                crel.LastName = m.LastName;
                crel.FirstName = m.FirstName;
                crel.Ssn = m.PerNo;
                crel.BirthDate = m.BirthDate;
                crel.RoleCode = m.Code;
                crel.RoleName = m.Name;
                crel.MakeNew();
                qPartSignatory psig = new qPartSignatory();
                psig.Type = (crel.Type == qCreditRelations.creltAuthorization ? (int)qPartSignatory.TypeEnum.Authorization : (int)qPartSignatory.TypeEnum.Procurement);
                psig.RoleCode = crel.RoleCode;
                psig.RoleName = crel.RoleName;
                partAuthList.Add(psig);
            }
        }
        else
        {
            string signat = cc.GetString("Signat");
            if (signat != null)
            {
                qCreditRelations crel = new qCreditRelations();
                crel.CreditReport = ccr.Sequence;
                crel.Type = qCreditRelations.creltAuthorization;
                crel.RoleName = signat;
                crel.MakeNew();
                qPartSignatory psig = new qPartSignatory();
                psig.Type = (int)qPartSignatory.TypeEnum.Authorization;
                psig.RoleCode = crel.RoleCode;
                psig.RoleName = crel.RoleName;
                partAuthList.Add(psig);
            }
        }
        qPart sigPart = cust;
        if (sigPart == null) { sigPart = CaseScoreMainCustomer; }
        if (sigPart != null)
        {
            qPartSignatory.SaveAuthList(sigPart, partAuthList, true);
        }
    }

    public void FetchSaveAuthorizationList(qPart sigPart)
    {
        var partAuthList = new List<qPartSignatory>();
        var authorizationList = cc.GetString("AuthorizationList");
        if (authorizationList == null || sigPart == null) { return; }

        var plugList = JsonConvert.DeserializeObject<List<PlugAuthorizationListNode>>(authorizationList);
        foreach (var m in plugList)
        {
            var psig = new qPartSignatory
            {
                Type = (m.Type == 1 ? (int)qPartSignatory.TypeEnum.Authorization : (int)qPartSignatory.TypeEnum.Procurement),
                RoleCode = m.Code,
                RoleName = m.Name
            };
            partAuthList.Add(psig);
        }
        if (!qPartSignatory.SaveAuthList(sigPart, partAuthList, true))
        {
            G.debug(0, "Unable to save authorization list");
        }
    }

    private void FetchSaveActivityList()
    {
        if (account == null) { return; }
        string sval = cc.GetString("ActivityList");
        if (sval != null)
        {
            List<PlugActivityListNode> plugList = JsonConvert.DeserializeObject<List<PlugActivityListNode>>(sval);
            qCaseActivity.ProcessPlugList(account, plugList, program: module.Name);
        }
    }

    private void FetchSavePayoutList()
    {
        if (account == null) { return; }
        string sval = cc.GetString("PayoutList");
        if (sval != null)
        {
            List<PlugPayoutListNode> plugList = JsonConvert.DeserializeObject<List<PlugPayoutListNode>>(sval);
            qCasePayout.ProcessPlugList(account, plugList, module.Name);
        }
    }

    private void FetchSaveCaseDocumentList()
    {
        if (account == null) { return; }
        string sval = cc.GetString("CaseDocumentList");
        if (sval != null)
        {
            List<PlugCaseDocumentListNode> plugList = JsonConvert.DeserializeObject<List<PlugCaseDocumentListNode>>(sval);
            qCaseDocuments.ProcessPlugList(account, plugList, module.Name);
        }
    }

    private void FetchSplitCaseInfo()
    {
        if (account == null) { return; }
        string sval = cc.GetString("SplitCaseInfo");
        if (sval != null)
        {
            PlugSplitCaseInfo = JsonConvert.DeserializeObject<PlugSplitCase>(sval);
        }
    }

    private void FetchSaveCaseVariableList()
    {
        if (account == null) { return; }
        string sval = cc.GetString("CaseVariableList");
        if (sval != null)
        {
            List<PlugCaseVariableUpdate> plugList = JsonConvert.DeserializeObject<List<PlugCaseVariableUpdate>>(sval);
            List<qCaseVariable> cvlist = qCaseVariable.GetList(account.CaseId);
            qCaseVariableGroup cvg = null;
            if (account.AgreementObj != null) { cvg = qCaseVariableGroup.Get(account.AgreementObj.CaseVariableGroup); }
            if (cvg == null) { cvg = qCaseVariableGroup.GetDefaultGroup(); }
            if (cvg == null) { return; }
            wCaseVariableGroup wcvg = cvg.MakeWObject();
            qPart mainCust = MainCustomer;
            foreach (PlugCaseVariableUpdate m in plugList)
            {
                int tag = m.Tag.ToSimpleValue();
                if (tag == qSystem.NULL)
                {
                    if (cust != null) { tag = cust.Id; }
                    else if (mainCust != null) { tag = mainCust.Id; }
                }
                if (tag == qSystem.NULL) { continue; }
                bool maincusttag = (mainCust != null && mainCust.Id == tag);
                wCaseVariableType wcvt = FindCaseVariableType(wcvg, m.TypeCode.ToSimpleValue(), maincusttag);
                if (wcvt == null)
                {
                    G.debug(0, "FetchSaveCaseVariableList type not found TypeCode=" + m.TypeCode.ToSimpleValue());
                    continue;
                }
                int cvtSeq = wcvt.CaseVariableType.ToSimpleValue();
                qCaseVariable cv = FindInCVList(cvlist, cvtSeq, tag);
                if (cv == null)
                {
                    cv = new qCaseVariable();
                    cv.Case = account.CaseId;
                    cv.VariableType = cvtSeq;
                    cv.Tag = tag;
                }
                bool anyChange = false;
                string oldInfo = cv.DescOfValue();
                bool bval = util.b2b(m.BValue);
                if (cv.Bvalue != bval) { cv.Bvalue = bval; anyChange = true; }
                qDecimal dval = util.d2d(m.DValue);
                if (cv.Dvalue != dval) { cv.Dvalue = dval; anyChange = true; }
                qMoney mval = util.m2m(m.MValue);
                if (cv.Mvalue != mval) { cv.Mvalue = mval; anyChange = true; }
                int ival = util.i2i(m.IValue);
                if (cv.Ivalue != ival) { cv.Ivalue = ival; anyChange = true; }
                if (cv.Svalue != m.SValue) { cv.Svalue = m.SValue; anyChange = true; }
                qDate dtval = util.date2date(m.DateValue);
                if (cv.Datevalue != dtval) { cv.Datevalue = dtval; anyChange = true; }
                if (cv.Sequence == qSystem.NULL)
                {
                    cv.MakeNew();
                    account.AddCaseEvent(qCase.evtCaseVariableChanged, $"{wcvt.Text} -> {cv.DescOfValue()}", null, null, module.Name);
                }
                else
                {
                    if (anyChange)
                    {
                        cv.Update();
                        account.AddCaseEvent(qCase.evtCaseVariableChanged, $"{wcvt.Text} {oldInfo} -> {cv.DescOfValue()}", null, null, module.Name);
                    }
                }
            }
        }
    }

    private qCaseVariable FindInCVList(List<qCaseVariable> list, int cvtype, int tag)
    {
        foreach (qCaseVariable cv in list)
        {
            if (cv.VariableType != cvtype) { continue; }
            if (cv.Tag != qSystem.NULL && cv.Tag == tag) { return cv; }
        }
        return null;
    }

    private wCaseVariableType FindCaseVariableType(wCaseVariableGroup cvg, int typecode, bool maincustomer)
    {
        if (cvg == null || typecode == qSystem.NULL) { return null; }
        wCaseVariableType cvtMainCustomer = null;
        wCaseVariableType cvtCoBuyer = null;
        if (cvg.Members != null)
        {
            foreach (wCaseVariableType cvt in cvg.Members)
            {
                if (cvt.LValue1 == qCaseVariableType.LValueList.MainCustomer)
                {
                    cvtMainCustomer = cvt;
                }
                else if (cvt.LValue1 == qCaseVariableType.LValueList.ForEachCobuyer)
                {
                    cvtCoBuyer = cvt;
                }
            }
        }
        wCaseVariableType cvtFound = null;
        if (maincustomer)
        {
            cvtFound = FindCVT(cvtMainCustomer, typecode);
        }
        else
        {
            cvtFound = FindCVT(cvtCoBuyer, typecode);
        }
        return cvtFound;
    }

    private wCaseVariableType FindCVT(wCaseVariableType cvt, int typecode)
    {
        if (cvt == null) { return null; }
        if (cvt.LValue1 == null)
        {
            if (cvt.Code != null && cvt.Code.Value == typecode) { return cvt; }
        }
        foreach (wCaseVariableType childcvt in cvt.Members)
        {
            wCaseVariableType cvtFound = FindCVT(childcvt, typecode);
            if (cvtFound != null) { return cvtFound; }
        }
        return null;
    }

    private void FetchSaveCustomerUpdateList()
    {
        if (account == null) { return; }
        string sval = cc.GetString("CustomerUpdateList");
        if (string.IsNullOrEmpty(sval)) { return; }

        List<PlugCustomerUpdate> plugList = JsonConvert.DeserializeObject<List<PlugCustomerUpdate>>(sval);
        foreach (PlugCustomerUpdate m in plugList)
        {
            qPart pa = null;
            var sequence = m.Sequence.ToSimpleValue();
            if (sequence == qSystem.NULL)
            {
                pa = CaseScore ? CaseScoreMainCustomer : MainCustomer;
            }
            else
            {
                pa = qPart.Get(sequence);
            }
            if (pa == null) { G.debug(0, "CustomerUpdateList: part not found: sequence=" + (m.Sequence)); continue; }
            if (m.UpdateCustomerRow.ToSimpleValue())
            {
                bool anyUpdate = false;
                if (m.FirstName != null && pa.FirstName != m.FirstName) { pa.FirstName = m.FirstName; anyUpdate = true; }
                if (m.LastName != null && pa.OrgLastName != m.LastName) { pa.OrgLastName = m.LastName; anyUpdate = true; }
                if (m.OrgPerNr != null && pa.OrgPerNr != m.OrgPerNr) { pa.OrgPerNr = m.OrgPerNr; anyUpdate = true; }
                if (m.BirthDate != null && util.bqDate2Datetime(pa.BirthDate) != m.BirthDate) { pa.BirthDate = new qDate(m.BirthDate.Value); anyUpdate = true; }
                if (m.CreditAccount != null && pa.CreditAccount != m.CreditAccount) { pa.CreditAccount = m.CreditAccount; anyUpdate = true; }
                if (m.SectorLabel != null)
                {
                    qSector se = qSector.FindSectorWithLabel(m.SectorLabel);
                    if (se != null)
                    {
                        pa.Sector = se.Sequence;
                        anyUpdate = true;
                    }
                    else
                    {
                        ThrowNoMatchError("Sector from external not found: " + m.SectorLabel, false);
                    }
                }
                if (m.ActivityLabel != null)
                {
                    qEconomicActivity ea = qEconomicActivity.GetWithLabel(m.ActivityLabel);
                    if (ea != null)
                    {
                        pa.Activity = ea.Code;
                        anyUpdate = true;
                    }
                    else
                    {
                        ThrowNoMatchError("Activity from external not found: " + m.ActivityLabel, false);
                    }
                }
                if (anyUpdate)
                {
                    pa.Update();
                    account.AddCaseEvent(qCase.evtInfo, "Customer updated: " + pa.Name, null, null, module.Name);
                }
            }
            if (m.AddressList != null) { ProcessAddressUpdateList(pa, m.AddressList); }
            if (m.KYCList != null) { qKycElement.ParKycNewPluginList(pa, m.KYCList); }
        }
    }

    private void ProcessAddressUpdateList(qPart part, List<PlugAddressUpdate> addressList)
    {
        if (part == null || addressList == null || addressList.Count == 0) { return; }

        List<qPartAddress> currentAddressList = new List<qPartAddress>();
        if (addressList.Any(x => x != null && x.MatchAddressUsingType))
        {
            G.debug(0, "ProcessAddressUpdateList: matchAddressUsingType is set to true");
            currentAddressList = qPartAddress.GetAddresses(part.Id);
        }

        foreach (PlugAddressUpdate m in addressList)
        {
            if (m == null) { continue; }

            qPartAddress paddr = null;
            if (m.MatchAddressUsingType)
            {
                if (string.IsNullOrEmpty(m.TypeUsageName))
                {
                    G.debug(0, "ProcessAddressUpdateList: TypeUsageName is missing. Skipping.");
                    continue;
                }

                var addressTypeId = qAddressType.FindAddressUsageI(qAddressType.MapAddressTypeUsageCode(m.TypeUsageName));
                if (addressTypeId == qSystem.NULL)
                {
                    G.debug(0, "ProcessAddressUpdateList: could not find address type. Skipping");
                    continue;
                }

                paddr = currentAddressList.FirstOrDefault(x => x.Type == addressTypeId);
            }
            else
            {
                paddr = qPartAddress.Get(m.Sequence.ToSimpleValue());
            }

            if (paddr == null)
            {
                paddr = new qPartAddress();
            }

            bool anyUpdate = false;
            if (m.Name != null && paddr.Name != m.Name) { paddr.Name = m.Name; anyUpdate = true; }
            if (m.Address1 != null && paddr.Address1 != m.Address1) { paddr.Address1 = m.Address1; anyUpdate = true; }
            if (m.Address2 != null && paddr.Address2 != m.Address2) { paddr.Address2 = m.Address2; anyUpdate = true; }
            if (m.Address3 != null && paddr.Address3 != m.Address3) { paddr.Address3 = m.Address3; anyUpdate = true; }

            if (m.Zip != null && paddr.Zip != m.Zip)
            {
                paddr.Zip = m.Zip; anyUpdate = true;
                qZip zip = qZip.GetByCode(paddr.Zip);
                if (zip != null)
                {
                    paddr.LocationCode = zip.LocationCode;
                    if (m.City == null && !qSystem.getParamValues().getBoolean("default", "disable_city_mapping_on_update", false))
                    {
                        paddr.City = zip.City;
                    }
                }
            }

            if (m.City != null && paddr.City != m.City)
            {
                paddr.City = m.City; anyUpdate = true;
                if (m.LocationCode == vRS.iNULL)
                {
                    qZip zip = qZip.GetByCity(paddr.City);
                    if (zip != null)
                    {
                        paddr.LocationCode = zip.LocationCode;
                        paddr.Zip = zip.Code;
                    }
                }
            }

            if (!string.IsNullOrEmpty(m.CountryCode))
            {
                qCountry country = qCountry.Get(m.CountryCode);
                if (country == null)
                {
                    ThrowNoMatchError("Country char code from external not found: " + m.CountryCode, true);
                }
                else
                {
                    var countryCode = (short)country.Sequence;
                    if (countryCode != paddr.CountryCode) { paddr.CountryCode = countryCode; anyUpdate = true; }
                    if (country.Name != paddr.Country) { paddr.Country = country.Name; anyUpdate = true; }
                }
            }
            else if (m.Country != null && paddr.Country != m.Country) { paddr.Country = m.Country; anyUpdate = true; }

            if (m.County != null && paddr.County != m.County) { paddr.County = m.County; anyUpdate = true; }
            if (m.Phone != null && paddr.Phone != m.Phone) { paddr.Phone = m.Phone; anyUpdate = true; }
            if (m.Fax != null && paddr.Fax != m.Fax) { paddr.Fax = m.Fax; anyUpdate = true; }
            if (m.Mobile != null && paddr.Mobile != m.Mobile) { paddr.Mobile = m.Mobile; anyUpdate = true; }
            if (m.EMail != null && paddr.EMail != m.EMail) { paddr.EMail = m.EMail; anyUpdate = true; }
            if (m.EInvoice != null && paddr.EInvoice != m.EInvoice) { paddr.EInvoice = m.EInvoice; anyUpdate = true; }
            if (m.LocationCode != null && paddr.LocationCode != util.i2i(m.LocationCode)) { paddr.LocationCode = util.i2i(m.LocationCode); anyUpdate = true; }

            if (anyUpdate)
            {
                if (paddr.Sequence != qSystem.NULL)
                {
                    paddr.Update();
                }
                else
                {
                    paddr.Part = part.Id;
                    if (string.IsNullOrEmpty(paddr.Name)) { paddr.Name = part.Name; }
                    int addressType = qSystem.NULL;
                    if (m.TypeUsageName != null) { addressType = qAddressType.FindAddressUsageI(qAddressType.MapAddressTypeUsageCode(m.TypeUsageName)); }
                    if (addressType == qSystem.NULL) { addressType = qSystem.getParamValues().getInteger("PreView", "PluginAddressType", qSystem.NULL); }
                    if (addressType == qSystem.NULL) { addressType = qAddressType.FindAddressUsageI(qAddressType.adtuResidence); }
                    if (addressType == qSystem.NULL) { G.debug(0, "ProcessAddressUpdateList: could not find address type"); }
                    paddr.Type = addressType;
                    paddr.MakeNew();
                }
            }
        }
    }

    private void FetchAddressList()
    {
        RawAddressList = cc.GetString("AddressList");
    }

    private void FetchSaveDebtInsuranceList()
    {
        if (account == null) { return; }
        string sval = cc.GetString("DebtInsuranceUpdateList");
        if (sval != null)
        {
            List<PlugDebtInsuranceUpdate> plugList = JsonConvert.DeserializeObject<List<PlugDebtInsuranceUpdate>>(sval);
            foreach (PlugDebtInsuranceUpdate m in plugList)
            {
                qDebtInsurance di = qDebtInsurance.Get(m.Sequence.ToSimpleValue());
                if (di != null && di.CaseId != account.CaseId) { G.debug(0, "PlugDebtInsuranceUpdate for wrong case, disequence=" + (m.Sequence)); continue; }
                if (di == null && m.Sequence != null) { G.debug(0, "PlugDebtInsuranceUpdate di not found, disequence=" + (m.Sequence)); continue; }

                if (di != null && m.DeleteRow.ToSimpleValue())
                {
                    account.AddCaseEvent(qCase.evtInfo, "Debtinsurance deleted by plugin", null, null, module.Name);
                    di.Delete();
                    TriggerRecalculate = true;
                    continue;
                }

                if (di == null)
                {
                    di = new qDebtInsurance();
                    di.CaseId = account.CaseId;
                    qDebtInsurType dit = qDebtInsurType.GetByCode(m.TypeCode.ToSimpleValue());
                    if (dit == null) { G.debug(0, "PlugDebtInsuranceUpdate di type not found, TypeCode=" + (m.TypeCode)); continue; }
                    di.Type = dit.Sequence;
                    qPart pa = qPart.Get(m.PartSequence.ToSimpleValue());
                    if (pa == null) { G.debug(0, "PlugDebtInsuranceUpdate part not found, PartSequence=" + (m.PartSequence)); continue; }
                    di.PartId = pa.Id;
                    account.AddCaseEvent(qCase.evtInfo, "Debtinsurance added for " + pa.Name, null, null, module.Name);
                    di.MakeNew();
                    TriggerRecalculate = true;
                }
                else
                {
                    bool anyUpdate = false;
                    if (m.TypeCode != null)
                    {
                        qDebtInsurType dit = qDebtInsurType.GetByCode(m.TypeCode.ToSimpleValue());
                        if (dit == null) { G.debug(0, "PlugDebtInsuranceUpdate TypeCode not found, TypeCode=" + (m.TypeCode)); continue; }
                        if (di.Type != dit.Sequence) { di.Type = dit.Sequence; anyUpdate = true; }
                        if (anyUpdate)
                        {
                            qPart pa = qPart.Get(di.PartId);
                            account.AddCaseEvent(qCase.evtInfo, "Debtinsurance updated: Name=" + pa?.Name, null, null, module.Name);
                            di.Update();
                            TriggerRecalculate = true;
                        }
                    }
                }
            }
        }
    }

    private bool FetchSaveTaxInfo(int idx)
    {
        string pre = String.Format("TXI_{0}/", idx + 1);
        string year = cc.GetString(pre + "Year");
        if (year == null) return false;
        qTaxInfo txi = new qTaxInfo();
        txi.CreditReport = ccr.Sequence;
        txi.Year = year;
        txi.Assets = new qMoney(cc.GetDecimal(pre + "Assets"));
        txi.GrossAmount = new qMoney(cc.GetDecimal(pre + "GrossAmount"));
        txi.NetAmount = new qMoney(cc.GetDecimal(pre + "NetAmount"));
        txi.Tax = new qMoney(cc.GetDecimal(pre + "Tax"));
        txi.TaxClass = cc.GetString(pre + "TaxClass");
        txi.IncEmployment = new qMoney(cc.GetDecimal(pre + "IncEmployment"));
        txi.IncActiveBusiness = new qMoney(cc.GetDecimal(pre + "IncActiveBusiness"));
        txi.IncPassiveBusiness = new qMoney(cc.GetDecimal(pre + "IncPassiveBusiness"));
        txi.MakeNew();
        return true;
    }

    private bool CopyManualFKInfo(qCreditReport currCreditReport)
    {
        qCreditReport manCreditReport = qCreditReport.GetManual(currCreditReport.Part);
        if (manCreditReport != null)
        {
            qDate limitDate = new qDate(DateTime.Now.Subtract(new TimeSpan(30 * 6, 0, 0, 0, 0)));
            qFinancialKeyInfo latestManFki = null;
            foreach (qFinancialKeyInfo fki in qFinancialKeyInfo.GetList(manCreditReport.Sequence))
            {
                if (fki.Manual && fki.TimeStamp > limitDate)
                {
                    if (latestManFki == null || fki.Sequence > latestManFki.Sequence)
                    {
                        latestManFki = fki;
                    }
                }
            }
            if (latestManFki != null)
            {
                if (!latestManFki.MakeClone()) { return false; }
                latestManFki.CreditReport = currCreditReport.Sequence;
                if (!latestManFki.MakeNew()) { return false; }
            }
        }
        return true;
    }

    private bool FetchSaveFKInfo(int idx)
    {
        string pre = String.Format("FKI_{0}/", idx + 1);
        string year = cc.GetString(pre + "Year");
        if (year == null) return false;

        qFinancialKeyInfo fki = new qFinancialKeyInfo();
        fki.CreditReport = ccr.Sequence;
        fki.Year = year;
        fki.Capital = new qMoney(cc.GetDecimal(pre + "Capital"));
        fki.CapitalRentabilityTotal = new qDecimal(cc.GetDecimal(pre + "CapitalRentabilityTotal"), 5);
        fki.CapitalTotal = new qMoney(cc.GetDecimal(pre + "CapitalTotal"));
        fki.CashBank = new qMoney(cc.GetDecimal(pre + "CashBank"));
        fki.CostFinancialGross = new qMoney(cc.GetDecimal(pre + "CostFinancialGross"));
        fki.CostFinancialNet = new qMoney(cc.GetDecimal(pre + "CostFinancialNet"));
        fki.EquityLiability = new qMoney(cc.GetDecimal(pre + "EquityLiability"));
        fki.LongTermDebt = new qMoney(cc.GetDecimal(pre + "LongTermDebt"));
        fki.NetResult = new qMoney(cc.GetDecimal(pre + "NetResult"));
        fki.PctCapital = new qDecimal(cc.GetDecimal(pre + "PctCapital"), 5);
        fki.PctLiquid = new qDecimal(cc.GetDecimal(pre + "PctLiquid"), 5);
        fki.PropertyImmaterial = new qMoney(cc.GetDecimal(pre + "PropertyImmaterial"));
        fki.RateCoverage = new qDecimal(cc.GetDecimal(pre + "RateCoverage"), 5);
        fki.Result = new qMoney(cc.GetDecimal(pre + "Result"));
        fki.ShareCapital = new qMoney(cc.GetDecimal(pre + "ShareCapital"));
        fki.StockCost = new qMoney(cc.GetDecimal(pre + "StockCost"));
        fki.StockValue = new qMoney(cc.GetDecimal(pre + "StockValue"));
        fki.TotalAsset = new qMoney(cc.GetDecimal(pre + "TotalAsset"));
        fki.TotalDebt = new qMoney(cc.GetDecimal(pre + "TotalDebt"));
        fki.Turnover = new qMoney(cc.GetDecimal(pre + "Turnover"));
        fki.AccountReceivables = new qMoney(cc.GetDecimal(pre + "AccountReceivables"));
        fki.LoanCapital = new qMoney(cc.GetDecimal(pre + "LoanCapital"));
        fki.PctLiquid2 = new qDecimal(cc.GetDecimal(pre + "PctLiquid2"), 5);
        fki.PctLiquid3 = new qDecimal(cc.GetDecimal(pre + "PctLiquid3"), 5);
        fki.CashFlow = MkCCMoney(pre + "CashFlow");
        fki.LossBuffer = MkCCMoney(pre + "LossBuffer");
        fki.OperCost = MkCCMoney(pre + "OperCost");
        fki.ResultYear = MkCCMoney(pre + "ResultYear");
        fki.PropOper = MkCCMoney(pre + "PropOper");
        fki.PropFin = MkCCMoney(pre + "PropFin");
        fki.PropTot = MkCCMoney(pre + "PropTot");
        fki.ShortTermDebt = MkCCMoney(pre + "ShortTermDebt");
        fki.ResultGrade = MkCCDecimal(pre + "ResultGrade");
        fki.ResultOrd = MkCCMoney(pre + "ResultOrd");
        fki.Assets = MkCCMoney(pre + "Assets");
        fki.CapRntbtyOwn = MkCCDecimal(pre + "CapRntbtyOwn");
        fki.Employees = cc.GetInt(pre + "Employees");
        fki.Allocations = MkCCMoney(pre + "Allocations");
        fki.IncomeFinGross = MkCCMoney(pre + "IncomeFinancialGross");
        fki.Depreciation = MkCCMoney(pre + "Depreciation");
        fki.IncomeOther = MkCCMoney(pre + "IncomeOther");
        fki.MakeNew();
        return true;
    }

    private void FetchSaveRelations()
    {
        if (PlugPartRelations == null) { return; }
        foreach (PlugRelationListNode rln in PlugPartRelations)
        {
            qCreditRelations crel = new qCreditRelations();
            crel.CreditReport = ccr.Sequence;
            crel.Type = qCreditRelations.creltRelation;
            crel.LastName = rln.LastName;
            crel.FirstName = rln.FirstName;
            crel.Ssn = rln.OrgPerNr;
            crel.BirthDate = util.date2date(rln.BirthDate);

            string rolename = null;
            if (rln.RelationTypeName != null) { rolename = rln.RelationTypeName; }
            else if (rln.UsageName != null)
            {
                qRelationType rt = qRelationType.GetByUsage(rln.UsageName);
                rolename = rt != null ? rt.Text : rln.UsageName;
            }
            crel.RoleName = rolename;

            if (rln.Details != null)
            {
                foreach (PlugRelationDetailListNode md in rln.Details)
                {
                    if (md.UsageName == "rdtUsageStakePercent" && md.ValueText != null)
                    {
                        Decimal dval;
                        if (Decimal.TryParse(md.ValueText, out dval))
                        {
                            crel.StakePercent = new qDecimal(dval);
                            break;
                        }
                    }
                }
            }
            crel.MakeNew();
        }
    }

    private void FetchSaveDuplicateHits()
    {
        if (PlugPartDuplicateHitList == null) { return; }
        foreach (PlugDuplicateHitListNode pm in PlugPartDuplicateHitList)
        {
            qCreditRelations crel = new qCreditRelations();
            crel.CreditReport = ccr.Sequence;
            crel.Type = qCreditRelations.creltDuplicateHits;
            crel.LastName = pm.LastName;
            crel.FirstName = pm.FirstName;
            crel.Ssn = pm.OrgPerNr;
            crel.ExternalRef = pm.ExternalRef;
            crel.BirthDate = util.date2date(pm.BirthDate);
            crel.D1 = util.d2d(pm.HitPercent);
            crel.Address1 = pm.Address1;
            crel.City = pm.City;
            crel.Country = pm.Country;
            crel.Zip = pm.Zip;
            crel.Phone = pm.Phone;
            crel.Mobile = pm.Mobile;
            crel.EMail = pm.EMail;
            crel.Info = pm.Info;
            crel.MakeNew();
        }
    }

    private qDecimal MkCCDecimal(string name)
    {
        qDecimal qdval = null;
        decimal dval = cc.GetDecimal(name);
        if (dval != PlugConst.dNULL)
        {
            qdval = new qDecimal(dval, 5);
        }
        return qdval;
    }

    private qDecimal MkCCDecimal(decimal dval)
    {
        qDecimal qdval = null;
        if (dval != PlugConst.dNULL)
        {
            qdval = new qDecimal(dval, 5);
        }
        return qdval;
    }

    private qMoney MkCCMoney(string name)
    {
        qMoney qdval = null;
        decimal dval = cc.GetDecimal(name);
        if (dval != PlugConst.dNULL)
        {
            qdval = new qMoney(dval);
        }
        return qdval;
    }

    private qMoney MkCCMoney(decimal dval)
    {
        qMoney qdval = null;
        if (dval != PlugConst.dNULL)
        {
            qdval = new qMoney(dval);
        }
        return qdval;
    }

    private int MkCCInt(int ival)
    {
        int qival = qSystem.NULL;
        if (ival != PlugConst.iNULL)
        {
            qival = ival;
        }
        return qival;
    }

    private qDate MkCCDateTime(DateTime dtval)
    {
        qDate qdtval = null;
        if (dtval != PlugConst.dtNULL)
        {
            qdtval = new qDate(dtval);
        }
        return qdtval;
    }

    private bool SaveCSLInfo()
    {
        foreach (qCreditScoringLine csLine in csLines)
        {
            csLine.CreditReport = ccr.Sequence;
            csLine.MakeNew();
        }
        return true;
    }

    private static void ListAllTypes(Assembly a)
    {
        G.debug(0, "Types in " + a.FullName);
        Type[] types = a.GetTypes();
        foreach (Type t in types)
        {
            G.debug(0, "Type: " + t);
        }
    }

    private static void ListAllMembers(Assembly a, string cl)
    {
        G.debug(0, "Members in  " + cl);
        Type clType = a.GetType(cl);
        MemberInfo[] mi = clType.GetMembers();
        foreach (MemberInfo m in mi)
        {
            string x = String.Format("Type {0}: {1}", m.MemberType.ToString(), m);
            G.debug(0, x);
        }
    }

    public static string GetReviewRemarksList(int cu_customer)
    {
        vRS vrs = new vRS();
        vrs.put("ReportName", "pvRemarks");
        vrs.put("OutputType", 1);

        vrs.putTableStart("ReportParams", "ss", "ParamName|ParamValue");
        vrs.putTableCell("cu_customer");
        vrs.putTableCell(cu_customer);
        vrs.putTableEndRow();
        vrs.putTableEnd();

        vrs = qSystem.getContext().ExtRV.CallApi("requestReport", vrs);
        if (vrs != null)
        {
            StringWriter ads = new StringWriter();
            XmlTextWriter xmlw = new XmlTextWriter(ads);
            xmlw.WriteStartElement("REMARKSLIST");
            for (int ridx = 1; vrs.getTableRow("resultset", ridx) > 0; ++ridx)
            {
                xmlw.WriteStartElement("REMARK");
                WriteElement(xmlw, "CALCULATION_DT", vrs.getTableCell(2));
                WriteElement(xmlw, "REMARK_TYPE_CD", vrs.getTableCell(4));
                WriteElement(xmlw, "REMARK_ID", vrs.getTableCell(5));
                WriteElement(xmlw, "REMARK_CD", vrs.getTableCell(6));
                WriteElement(xmlw, "REMARK_AMT", vrs.getTableCell(7));
                WriteElement(xmlw, "REMARK_START_DT", vrs.getTableCell(8));
                WriteElement(xmlw, "REMARK_END_DT", vrs.getTableCell(9));
                WriteElement(xmlw, "REMARK_STATUS", vrs.getTableCell(10));
                WriteElement(xmlw, "EFFECTIVE_FROM_DTTM", vrs.getTableCell(11));
                WriteElement(xmlw, "EFFECTIVE_TO_DTTM", vrs.getTableCell(12));
                xmlw.WriteEndElement();
            }
            xmlw.WriteEndElement();
            xmlw.Flush();
            return ads.ToString();
        }
        return null;
    }

    public static void WriteElement(XmlTextWriter xmlw, string name, string txt)
    {
        xmlw.WriteStartElement(name);
        if (txt != null) { xmlw.WriteValue(txt); }
        xmlw.WriteEndElement();
    }

    private List<PlugCaseEvent> FillPlugCaseEvents(qCase ca)
    {
        List<qCaseEvents> eventList = qCaseEvents.GetList(ca.CaseId);
        List<PlugCaseEvent> list = new List<PlugCaseEvent>();
        foreach (qCaseEvents ce in eventList)
        {
            PlugCaseEvent m = new PlugCaseEvent();
            m.Type = ce.EventLog.ToNullable();
            m.EventDate = util.bqDate2Datetime(ce.EventDate);
            m.Notation = ce.Notation;
            m.Program = ce.Program;
            m.P1 = ce.P1.ToNullable();
            m.P2 = ce.P2.ToNullable();
            m.D1 = util.bqDecimal2Dec(ce.D1);
            m.M1 = util.bqMoney2Dec(ce.M1);
            list.Add(m);
        }
        return list;
    }

    private List<PlugCasePrintGroup> FillPlugCaseDocumentsInfo(qCase ca)
    {
        List<PlugCasePrintGroup> list = new List<PlugCasePrintGroup>();
        List<qCasePrintGroup> cpglist = qCasePrintGroup.GetList(ca.CaseId, qSystem.NULL, true);
        if (cpglist != null)
        {
            foreach (qCasePrintGroup cpg in cpglist)
            {
                PlugCasePrintGroup plugcpg = new PlugCasePrintGroup();
                List<qCasePrint> cplist = qCasePrint.GetCasePrintList(cpg.Sequence);
                plugcpg.PrintList = FillPlugCasePrints(cplist);
                list.Add(plugcpg);
            }
        }
        return list;
    }
}


