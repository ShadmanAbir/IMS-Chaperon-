using AutoMapper;
using IMS.Models;
using IMS.ViewModels;

namespace IMS.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Customer mappings
            CreateMap<Customer, CustomerViewModel>();
            CreateMap<CustomerViewModel, Customer>();

            // Vendor mappings
            CreateMap<Vendor, VendorViewModel>();
            CreateMap<VendorViewModel, Vendor>();

            // Product mappings
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.ProductId))
                .ForMember(dest => dest.ImageFile, opt => opt.Ignore()); // Ignore file upload during mapping
            CreateMap<ProductViewModel, Product>()
                .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.ProductId))
                .ForMember(dest => dest.ImagePath, opt => opt.MapFrom(src => src.ImagePath))
                .ForMember(dest => dest.BarcodeImagePath, opt => opt.MapFrom(src => src.BarcodeImagePath))
                .ForMember(dest => dest.QRCodeImagePath, opt => opt.MapFrom(src => src.QRCodeImagePath));

            // UnitConversion mappings
            CreateMap<UnitConversion, UnitConversionViewModel>();
            CreateMap<UnitConversionViewModel, UnitConversion>();

            // Purchase mappings
            CreateMap<PurchaseTransaction, PurchaseViewModel>()
                .ForMember(dest => dest.VendorName, opt => opt.MapFrom(src => src.Vendor.Name))
                .ForMember(dest => dest.PurchaseItems, opt => opt.MapFrom(src => src.TransactionItems));
            CreateMap<PurchaseViewModel, PurchaseTransaction>();

            CreateMap<TransactionItem, PurchaseItemViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.UnitName, opt => opt.MapFrom(src => src.UnitConversion.UnitName));
            CreateMap<PurchaseItemViewModel, TransactionItem>();

            // Sale mappings
            CreateMap<SaleTransaction, SaleViewModel>()
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
                .ForMember(dest => dest.SaleItems, opt => opt.MapFrom(src => src.TransactionItems));
            CreateMap<SaleViewModel, SaleTransaction>();

            CreateMap<TransactionItem, SaleItemViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.UnitName, opt => opt.MapFrom(src => src.UnitConversion.UnitName));
            CreateMap<SaleItemViewModel, TransactionItem>();
            
            // ProductStock mappings
            CreateMap<ProductStock, ProductStockViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
                .ForMember(dest => dest.PurchaseReference, opt => opt.MapFrom(src => src.Purchase.PurchaseCode));
            CreateMap<ProductStockViewModel, ProductStock>();
            
            // Warehouse mappings
            CreateMap<Warehouse, WarehouseViewModel>().ReverseMap();
            
            // Inventory mappings
            CreateMap<Inventory, InventoryViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name));
            CreateMap<InventoryViewModel, Inventory>();
        }
    }
}