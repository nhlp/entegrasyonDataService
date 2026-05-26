using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NebimToUlustransIntegrator.Models
{
    public class NebimModelBase
    {
        public int ModelType { get; set; }
        public bool IsCompleted { get; set; } = true;
        public string ShipmentMethodCode { get; set; } = "2"; // Fixed
        public string DeliveryCompanyCode { get; set; } = "001"; // Fixed
        public string EShipmentStatusCode { get; set; } = "2"; // Fixed
        public string EShipmentNumber { get; set; } // S09EWAYBILLNO
        public bool IsOrderBase { get; set; } = true;
        public string WarehouseCode { get; set; } = "5"; // Fixed
        public string OfficeCode { get; set; } = "M"; // Fixed
    }

    public class NebimLine
    {
        public string UsedBarcode { get; set; } // S07SKOD
        
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DispOrderLineID { get; set; } // From GetDispOrder
        
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? OrderAsnLineID { get; set; } // From GetAsn
        
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? OrderLineID { get; set; } // From GetOrder
        
        public int Qty1 { get; set; } // S07TOPM
    }

    // Model 59: Toptan Satış İrsaliyesi (Wholesale Invoice/Delivery)
    public class Model59 : NebimModelBase
    {
        public Model59() { ModelType = 59; }
        public string StoreCode { get; set; } = "";
        public string ToWarehouseCode { get; set; } // S06FIRM ? "12"
        public string ToStoreCode { get; set; } // S06FIRM ? "12"
        public int CompanyCode { get; set; } = 1;
        public string ShippingPostalAddressID { get; set; } = "";
        public string ShippingDate { get; set; } // S09ISTR
        public string ShippingTime { get; set; } 
        public string OperationDate { get; set; }
        public string OperationTime { get; set; }
        public List<NebimLine> Lines { get; set; } = new List<NebimLine>();
    }

    // Model 60: Konsinye Sevk İrsaliyesi (Consignment Shipment)
    public class Model60 : NebimModelBase
    {
        public Model60() { ModelType = 60; }
        public string ShippingNumber { get; set; } = "";
        public string CustomerCode { get; set; } // S06FIRM
        public string Description { get; set; } = "";
        public string InternalDescription { get; set; } = "";
        public bool IsLocked { get; set; } = false;
        public bool IsPickingBase { get; set; } = false;
        public bool IsReturn { get; set; } = false;
        public string BillingPostalAddressID { get; set; } = "";
        public string ShippingPostalAddressID { get; set; } = "";
        public string OperationDate { get; set; }
        public string OperationTime { get; set; }
        public string ShippingDate { get; set; }
        public string ShippingTime { get; set; }
        public string Series { get; set; } = "";
        public int SeriesNumber { get; set; } = 0;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SubCurrAccID { get; set; }
        public List<NebimLine> Lines { get; set; } = new List<NebimLine>();
    }

    // Model 54: İhracat İrsaliyesi (Export Delivery)
    public class Model54 : NebimModelBase
    {
        public Model54() { ModelType = 54; }
        public string BillingPostalAddressID { get; set; } = "";
        public string CustomerCode { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SubCurrAccID { get; set; }
        public string Description { get; set; } = "";
        public string ExportFileNumber { get; set; } = "";
        public string ImportFileNumber { get; set; } = "";
        public string InternalDescription { get; set; } = "";
        public bool IsReturn { get; set; } = false;
        public string OperationDate { get; set; }
        public string OperationTime { get; set; }
        public string Series { get; set; } = "";
        public int SeriesNumber { get; set; } = 0;
        public string ShippingDate { get; set; }
        public string ShippingTime { get; set; }
        public string ShippingPostalAddressID { get; set; } = "";
        public string StoreCode { get; set; } = "";
        public List<NebimLine> Lines { get; set; } = new List<NebimLine>();
    }

    // Model 55: Inbound Integration (Purchasing/Return)
    public class Model55 : NebimModelBase
    {
        public Model55() { ModelType = 55; }
        public int CompanyCode { get; set; } = 1;
        public string VendorCode { get; set; } // S16FIRM
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SubCurrAccID { get; set; }
        public string Series { get; set; } = "C";
        public int SeriesNumber { get; set; } // S16IRSN
        public bool DisableArrangeShipmentType { get; set; } = true;
        public bool IsOrderAsnBase { get; set; } = true;
        public string OperationDate { get; set; } // S16IRST
        public string OperationTime { get; set; } // S16IZMN (or extract)
        public string ShippingDate { get; set; } 
        public string ShippingTime { get; set; } 
        public bool IsReturn { get; set; } = false;
        public string InternalDescription { get; set; } = "";
        public string ExportFileNumber { get; set; } = "";
        public string ImportFileNumber { get; set; } = ""; // S16IRSN
        public string Description { get; set; } = "";
        public List<NebimLine> Lines { get; set; } = new List<NebimLine>();
    }

    // Logic Helper for 1-S, 1-WS, 1-ES
    public static class ModelMapper
    {
        public static NebimModelBase? CreateModel(string? typePrefix)
        {
            if (string.IsNullOrEmpty(typePrefix)) return null;
            if (typePrefix.StartsWith("1-S")) return new Model59();
            if (typePrefix.StartsWith("1-WS")) return new Model60();
            if (typePrefix.StartsWith("1-ES")) return new Model54();
            if (typePrefix.StartsWith("IP")) return new Model55();
            return null;
        }
    }

    // Result model for Outbound Order integration
    public class OutboundOrderResult
    {
        public string OrderXml { get; set; } = "";
        public string FlowThroughXml { get; set; } = "";
    }
}
