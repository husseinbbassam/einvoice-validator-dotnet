using System.Collections.Frozen;

namespace EInvoiceExplainer.Rules;

/// <summary>
/// Code values accepted by the code list rules, matching the official artefacts 1.3.17.
/// Lists change about twice a year. CompareWithOfficial reports any difference from a newer release.
/// </summary>
internal static class CodeLists
{
    /// <summary>UNTDID 1001, types a UBL Invoice may have.</summary>
    public static readonly FrozenSet<string> InvoiceTypes = Parse("""
        71 80 81 82 84 102 130 202 203 204 211 218 219 295 325 326 331 380 382 383 384 385 386 387 388 389 390
        393 394 395 456 457 471 472 473 500 501 527 553 575 623 633 751 780 817 870 875 876 877 935
        """);

    /// <summary>UNTDID 1001, types a UBL CreditNote may have.</summary>
    public static readonly FrozenSet<string> CreditNoteTypes = Parse("""
        81 83 261 262 296 308 381 396 420 458 502 503 532
        """);

    /// <summary>ISO 4217.</summary>
    public static readonly FrozenSet<string> Currencies = Parse("""
        AED AFN ALL AMD AOA ARS AUD AWG AZN BAM BBD BDT BHD BIF BMD BND BOB BOV BRL BSD BTN BWP BYN BZD CAD CDF
        CHE CHF CHW CLF CLP CNH CNY COP COU CRC CUP CVE CZK DJF DKK DOP DZD EGP ERN ETB EUR FJD FKP GBP GEL GHS
        GIP GMD GNF GTQ GYD HKD HNL HTG HUF IDR ILS INR IQD IRR ISK JMD JOD JPY KES KGS KHR KMF KPW KRW KWD KYD
        KZT LAK LBP LKR LRD LSL LYD MAD MDL MGA MKD MMK MNT MOP MRU MUR MVR MWK MXN MXV MYR MZN NAD NGN NIO NOK
        NPR NZD OMR PAB PEN PGK PHP PKR PLN PYG QAR RON RSD RUB RWF SAR SBD SCR SDG SEK SGD SHP SLE SOS SRD SSP
        STN SVC SYP SZL THB TJS TMT TND TOP TRY TTD TWD TZS UAH UGX USD USN UYI UYU UYW UZS VES VED VND VUV WST
        XAF XAG XAU XBA XBB XBC XBD XCD XCG XDR XOF XPD XPF XPT XSU XTS XUA XXX YER ZAR ZMW ZWG
        """);

    /// <summary>ISO 3166-1 alpha-2, plus 1A (Kosovo) and XI (Northern Ireland).</summary>
    public static readonly FrozenSet<string> Countries = Parse("""
        1A AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV
        BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ DE DJ DK DM DO DZ EC EE EG EH ER ES ET
        FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU ID IE IL IM
        IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD
        ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE
        PF PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST
        SV SX SY SZ TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS
        XI YE YT ZA ZM ZW
        """);

    /// <summary>UNTDID 4461.</summary>
    public static readonly FrozenSet<string> PaymentMeans = Parse("""
        1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 28 29 30 31 32 33 34 35 36 37 38
        39 40 41 42 43 44 45 46 47 48 49 50 51 52 53 54 55 56 57 58 59 60 61 62 63 64 65 66 67 68 69 70 74 75 76
        77 78 91 92 93 94 95 96 97 98 ZZZ
        """);

    /// <summary>UNTDID 2005, the values EN 16931 allows.</summary>
    public static readonly FrozenSet<string> VatPointDates = Parse("""
        3 35 432
        """);

    /// <summary>UNTDID 5305, the values EN 16931 allows.</summary>
    public static readonly FrozenSet<string> VatCategories = Parse("""
        AE L M E S Z G O K B
        """);

    /// <summary>UNTDID 5189, the values EN 16931 allows.</summary>
    public static readonly FrozenSet<string> AllowanceReasons = Parse("""
        41 42 60 62 63 64 65 66 67 68 70 71 88 95 100 102 103 104 105
        """);

    /// <summary>UNTDID 7161.</summary>
    public static readonly FrozenSet<string> ChargeReasons = Parse("""
        AA AAA AAC AAD AAE AAF AAH AAI AAS AAT AAV AAY AAZ ABA ABB ABC ABD ABF ABK ABL ABN ABR ABS ABT ABU ACF
        ACG ACH ACI ACJ ACK ACL ACM ACS ADC ADE ADJ ADK ADL ADM ADN ADO ADP ADQ ADR ADT ADW ADY ADZ AEA AEB AEC
        AED AEF AEH AEI AEJ AEK AEL AEM AEN AEO AEP AES AET AEU AEV AEW AEX AEY AEZ AJ AU CA CAB CAD CAE CAF CAI
        CAJ CAK CAL CAM CAN CAO CAP CAQ CAR CAS CAT CAU CAV CAW CAX CAY CAZ CD CG CS CT DAB DAD DAC DAF DAG DAH
        DAI DAJ DAK DAL DAM DAN DAO DAP DAQ DL EG EP ER FAA FAB FAC FC FH FI GAA HAA HD HH IAA IAB ID IF IR IS KO
        L1 LA LAA LAB LF MAE MI ML NAA OA PA PAA PC PL PRV RAB RAC RAD RAF RE RF RH RV SA SAA SAD SAE SAI SG SH
        SM SU TAB TAC TT TV V1 V2 WH XAA YY ZZZ
        """);

    private static FrozenSet<string> Parse(string codes) =>
        codes.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToFrozenSet(StringComparer.Ordinal);
}
