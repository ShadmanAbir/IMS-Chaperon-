using AutoMapper;
using IMS.Data;
using IMS.Models;
using IMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IMS.Services
{
    public class GenericService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public GenericService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // Customer Methods
        public async Task<IEnumerable<CustomerViewModel>> GetAllCustomersAsync()
        {
            var customers = await _context.Customers.ToListAsync();
            return _mapper.Map<IEnumerable<CustomerViewModel>>(customers);
        }

        public async Task<CustomerViewModel?> GetCustomerByIdAsync(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            return customer == null ? null : _mapper.Map<CustomerViewModel>(customer);
        }

        public async Task<CustomerViewModel> CreateCustomerAsync(CustomerViewModel customerVm)
        {
            var customer = _mapper.Map<Customer>(customerVm);
            customer.CreatedDate = DateTime.UtcNow;
            
            if (string.IsNullOrEmpty(customer.CustomerCode))
            {
                customer.CustomerCode = $"CUST{DateTime.Now:yyyyMMddHHmmss}";
            }
            
            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<CustomerViewModel>(customer);
        }

        public async Task<CustomerViewModel> UpdateCustomerAsync(CustomerViewModel customerVm)
        {
            var customer = await _context.Customers.FindAsync(customerVm.CustomerId);
            if (customer == null)
                throw new InvalidOperationException("Customer not found");

            _mapper.Map(customerVm, customer);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<CustomerViewModel>(customer);
        }

        public async Task<bool> DeleteCustomerAsync(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null) return false;

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();
            return true;
        }

        // Vendor Methods
        public async Task<IEnumerable<VendorViewModel>> GetAllVendorsAsync()
        {
            var vendors = await _context.Vendors.ToListAsync();
            return _mapper.Map<IEnumerable<VendorViewModel>>(vendors);
        }

        public async Task<IEnumerable<VendorViewModel>> SearchVendorsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await GetAllVendorsAsync();
            }

            var vendors = await _context.Vendors
                .Where(v => v.Name.Contains(searchTerm) || 
                           (v.PhoneNumber != null && v.PhoneNumber.Contains(searchTerm)))
                .ToListAsync();

            return _mapper.Map<IEnumerable<VendorViewModel>>(vendors);
        }

        public async Task<VendorViewModel?> GetVendorByIdAsync(int id)
        {
            var vendor = await _context.Vendors.FindAsync(id);
            return vendor == null ? null : _mapper.Map<VendorViewModel>(vendor);
        }

        public async Task<VendorViewModel> CreateVendorAsync(VendorViewModel vendorVm)
        {
            var vendor = _mapper.Map<Vendor>(vendorVm);
            vendor.CreatedDate = DateTime.UtcNow;
            
            if (string.IsNullOrEmpty(vendor.VendorCode))
            {
                vendor.VendorCode = $"VEND{DateTime.Now:yyyyMMddHHmmss}";
            }
            
            _context.Vendors.Add(vendor);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<VendorViewModel>(vendor);
        }

        public async Task<VendorViewModel> UpdateVendorAsync(VendorViewModel vendorVm)
        {
            var vendor = await _context.Vendors.FindAsync(vendorVm.VendorId);
            if (vendor == null)
                throw new InvalidOperationException("Vendor not found");

            _mapper.Map(vendorVm, vendor);
            await _context.SaveChangesAsync();
            
            return _mapper.Map<VendorViewModel>(vendor);
        }

        public async Task<bool> DeleteVendorAsync(int id)
        {
            var vendor = await _context.Vendors.FindAsync(id);
            if (vendor == null) return false;

            _context.Vendors.Remove(vendor);
            await _context.SaveChangesAsync();
            return true;
        }

        // Warehouse Methods
        public async Task<List<WarehouseViewModel>> GetAllWarehousesAsync()
        {
            var warehouses = await _context.Warehouses
                .Where(w => w.IsActive)
                .OrderBy(w => w.Name)
                .ToListAsync();

            return _mapper.Map<List<WarehouseViewModel>>(warehouses);
        }

        public async Task<WarehouseViewModel?> GetWarehouseByIdAsync(int id)
        {
            var warehouse = await _context.Warehouses.FindAsync(id);
            return warehouse != null ? _mapper.Map<WarehouseViewModel>(warehouse) : null;
        }

        public async Task<WarehouseViewModel> CreateWarehouseAsync(WarehouseViewModel viewModel)
        {
            var warehouse = _mapper.Map<Warehouse>(viewModel);
            warehouse.CreatedDate = DateTime.Now;
            
            _context.Warehouses.Add(warehouse);
            await _context.SaveChangesAsync();

            return _mapper.Map<WarehouseViewModel>(warehouse);
        }

        public async Task UpdateWarehouseAsync(WarehouseViewModel viewModel)
        {
            var existingWarehouse = await _context.Warehouses.FindAsync(viewModel.Id);
            if (existingWarehouse == null)
                throw new KeyNotFoundException($"Warehouse with ID {viewModel.Id} not found");

            _mapper.Map(viewModel, existingWarehouse);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteWarehouseAsync(int id)
        {
            var warehouse = await _context.Warehouses.FindAsync(id);
            if (warehouse != null)
            {
                _context.Warehouses.Remove(warehouse);
                await _context.SaveChangesAsync();
            }
        }

        // Customer Transaction History Methods
        public async Task<IEnumerable<SaleTransaction>> GetCustomerTransactionHistoryAsync(int customerId)
        {
            return await _context.SaleTransactions
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(s => s.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Where(s => s.CustomerId == customerId)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
        }

        public async Task<decimal> GetCustomerTotalBalanceAsync(int customerId)
        {
            var customer = await _context.Customers.FindAsync(customerId);
            return (customer?.TotalAdvanceAmount ?? 0) - (customer?.TotalDueAmount ?? 0);
        }

        // Vendor Transaction History Methods
        public async Task<IEnumerable<PurchaseTransaction>> GetVendorTransactionHistoryAsync(int vendorId)
        {
            return await _context.PurchaseTransactions
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(p => p.TransactionItems)
                    .ThenInclude(ti => ti.Batch)
                .Where(p => p.VendorId == vendorId)
                .OrderByDescending(p => p.PurchaseDate)
                .ToListAsync();
        }

        public async Task<decimal> GetVendorTotalBalanceAsync(int vendorId)
        {
            var vendor = await _context.Vendors.FindAsync(vendorId);
            return (vendor?.TotalAdvanceAmount ?? 0) - (vendor?.TotalDueAmount ?? 0);
        }
    }
}