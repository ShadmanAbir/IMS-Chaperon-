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
                .ForMember(dest => dest.VendorName, opt => opt.MapFrom(src => src.Vendor != null ? src.Vendor.Name : null))
                .ForMember(dest => dest.ImageFile, opt => opt.Ignore()) // Ignore file upload during mapping
                .ForMember(dest => dest.Variants, opt => opt.Ignore()); // Loaded separately with stock info
            CreateMap<ProductViewModel, Product>()
                .ForMember(dest => dest.Variants, opt => opt.Ignore())
                .ForMember(dest => dest.Vendor, opt => opt.Ignore());

            // Variant mappings
            CreateMap<ProductVariant, ProductVariantViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.AttributeValueIds, opt => opt.MapFrom(src => src.AttributeValues.Select(av => av.ProductAttributeValueId)))
                .ForMember(dest => dest.AttributeSummary, opt => opt.MapFrom(src =>
                    string.Join(", ", src.AttributeValues.Select(av => av.AttributeValue.Attribute.Name + ": " + av.AttributeValue.Value))))
                .ForMember(dest => dest.TotalStock, opt => opt.MapFrom(src => src.Inventories.Where(i => !i.IsDeleted).Sum(i => i.Quantity)));
            CreateMap<ProductVariantViewModel, ProductVariant>()
                .ForMember(dest => dest.Product, opt => opt.Ignore())
                .ForMember(dest => dest.AttributeValues, opt => opt.Ignore());

            // Attribute mappings
            CreateMap<ProductAttribute, AttributeViewModel>()
                .ForMember(dest => dest.Values, opt => opt.MapFrom(src => src.Values.Where(v => !v.IsDeleted)));
            CreateMap<AttributeViewModel, ProductAttribute>()
                .ForMember(dest => dest.Values, opt => opt.Ignore());
            CreateMap<ProductAttributeValue, AttributeValueViewModel>()
                .ForMember(dest => dest.AttributeName, opt => opt.MapFrom(src => src.Attribute.Name));
            CreateMap<AttributeValueViewModel, ProductAttributeValue>()
                .ForMember(dest => dest.Attribute, opt => opt.Ignore());

            // PackConversion mappings
            CreateMap<PackConversion, PackConversionViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
                .ForMember(dest => dest.FromVariantName, opt => opt.MapFrom(src => src.FromVariant.VariantName))
                .ForMember(dest => dest.ToVariantName, opt => opt.MapFrom(src => src.ToVariant.VariantName));
            CreateMap<PackConversionViewModel, PackConversion>()
                .ForMember(dest => dest.Product, opt => opt.Ignore())
                .ForMember(dest => dest.FromVariant, opt => opt.Ignore())
                .ForMember(dest => dest.ToVariant, opt => opt.Ignore());

            // Purchase mappings
            CreateMap<PurchaseTransaction, PurchaseViewModel>()
                .ForMember(dest => dest.VendorName, opt => opt.MapFrom(src => src.Vendor.Name))
                .ForMember(dest => dest.PurchaseItems, opt => opt.MapFrom(src => src.TransactionItems));
            CreateMap<PurchaseViewModel, PurchaseTransaction>();

            CreateMap<TransactionItem, PurchaseItemViewModel>()
                .ForMember(dest => dest.VariantName, opt => opt.MapFrom(src => src.ProductVariant.Product.Name + " - " + src.ProductVariant.VariantName))
                .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
                .ForMember(dest => dest.BatchNumber, opt => opt.MapFrom(src => src.Batch != null ? src.Batch.BatchNumber : string.Empty))
                .ForMember(dest => dest.ExpiryDate, opt => opt.MapFrom(src => src.Batch != null ? src.Batch.ExpiryDate : null))
                .ForMember(dest => dest.ManufactureDate, opt => opt.MapFrom(src => src.Batch != null ? src.Batch.ManufactureDate : null));
            CreateMap<PurchaseItemViewModel, TransactionItem>()
                .ForMember(dest => dest.Batch, opt => opt.Ignore());

            // Sale mappings
            CreateMap<SaleTransaction, SaleViewModel>()
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
                .ForMember(dest => dest.SaleItems, opt => opt.MapFrom(src => src.TransactionItems));
            CreateMap<SaleViewModel, SaleTransaction>();

            CreateMap<TransactionItem, SaleItemViewModel>()
                .ForMember(dest => dest.VariantName, opt => opt.MapFrom(src => src.ProductVariant.Product.Name + " - " + src.ProductVariant.VariantName))
                .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
                .ForMember(dest => dest.BatchNumber, opt => opt.MapFrom(src => src.Batch != null ? src.Batch.BatchNumber : null))
                .ForMember(dest => dest.ExpiryDate, opt => opt.MapFrom(src => src.Batch != null ? src.Batch.ExpiryDate : null))
                .ForMember(dest => dest.PurchasePrice, opt => opt.MapFrom(src => src.ProductVariant.PurchasePrice));
            CreateMap<SaleItemViewModel, TransactionItem>()
                .ForMember(dest => dest.Batch, opt => opt.Ignore());

            // Warehouse mappings
            CreateMap<Warehouse, WarehouseViewModel>().ReverseMap();

            // Inventory mappings
            CreateMap<Inventory, InventoryViewModel>()
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.ProductVariant.Product.Name))
                .ForMember(dest => dest.VariantName, opt => opt.MapFrom(src => src.ProductVariant.VariantName))
                .ForMember(dest => dest.Sku, opt => opt.MapFrom(src => src.ProductVariant.Sku))
                .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
                .ForMember(dest => dest.BatchNumber, opt => opt.MapFrom(src => src.Batch.BatchNumber))
                .ForMember(dest => dest.ExpiryDate, opt => opt.MapFrom(src => src.Batch.ExpiryDate))
                .ForMember(dest => dest.SellingPrice, opt => opt.MapFrom(src => src.ProductVariant.SellingPrice))
                .ForMember(dest => dest.ReorderLevel, opt => opt.MapFrom(src => src.ProductVariant.ReorderLevel));
        }
    }
}
