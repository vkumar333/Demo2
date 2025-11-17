using System.Collections.Generic;
using System.Linq;
using API_Test3.Controllers;
using API_Test3.Data;
using API_Test3.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace TestProject1
{
    
    // Simple in‑memory test double (no Moq required)
    internal class FakeCustomerRepository : ICustomerRepository
    {
        private readonly List<Customers> _store = new();
        public int AddCalls { get; private set; }
        public int GetAllCalls { get; private set; }
        public int GetByIdCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int DeleteCalls { get; private set; }
        public IReadOnlyList<Customers> Store => _store;

        public void AddCustomer(Customers emp)
        {
            AddCalls++;
            if (emp.CustomerID == 0)
                emp.CustomerID = _store.Count == 0 ? 1 : _store[^1].CustomerID + 1;
            _store.Add(emp);
        }

        public IEnumerable<Customers> GetAllEmployees()
        {
            GetAllCalls++;
            return _store;
        }

        public Customers? GetCustomerById(int id)
        {
            GetByIdCalls++;
            return _store.FirstOrDefault(c => c.CustomerID == id);
        }

        public void UpdateEmployee(Customers emp)
        {
            UpdateCalls++;
            var existing = _store.FirstOrDefault(c => c.CustomerID == emp.CustomerID);
            if (existing == null)
            {
                _store.Add(emp);
                return;
            }
            existing.FirstName = emp.FirstName;
            existing.LastName = emp.LastName;
            existing.Email = emp.Email;
        }

        public void DeleteEmployee(int id)
        {
            DeleteCalls++;
            _store.RemoveAll(c => c.CustomerID == id);
        }
    }

    public class CustomerControllerTests
    {
        private readonly FakeCustomerRepository _repo;
        private readonly CustomerController _sut;

        public CustomerControllerTests()
        {
            _repo = new FakeCustomerRepository();
            _sut = new CustomerController(_repo);
        }

        [Fact]
        public void GetAll_ReturnsOkWithList()
        {
            _repo.AddCustomer(new Customers { FirstName = "A" });

            var result = _sut.GetAll();

            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsAssignableFrom<IEnumerable<Customers>>(ok.Value);
            Assert.Single(list);
            Assert.Equal(1, _repo.GetAllCalls);
        }

        [Fact]
        public void Get_Found_ReturnsOk()
        {
            _repo.AddCustomer(new Customers { CustomerID = 10, FirstName = "X" });

            var result = _sut.Get(10);

            var ok = Assert.IsType<OkObjectResult>(result);
            var cust = Assert.IsType<Customers>(ok.Value);
            Assert.Equal(10, cust.CustomerID);
            Assert.Equal(1, _repo.GetByIdCalls);
        }

        [Fact]
        public void Get_NotFound_Returns404()
        {
            var result = _sut.Get(99);

            Assert.IsType<NotFoundResult>(result);
            Assert.Equal(1, _repo.GetByIdCalls);
        }

        [Fact]
        public void Create_NullBody_ReturnsBadRequest()
        {
            var result = _sut.Create(null);

            var bad = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Customer is null.", bad.Value);
            Assert.Equal(0, _repo.AddCalls);
        }

        [Fact]
        public void Create_Valid_ReturnsOkAndAdds()
        {
            var cust = new Customers { FirstName = "New" };

            var result = _sut.Create(cust);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Customer added successfully.", ok.Value);
            Assert.Equal(1, _repo.AddCalls);
            Assert.Single(_repo.Store);
        }

        [Fact]
        public void Update_NullBody_ReturnsBadRequest()
        {
            var result = _sut.Update(5, null);

            var bad = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Customer is null.", bad.Value);
            Assert.Equal(0, _repo.UpdateCalls);
        }

        [Fact]
        public void Update_Valid_SetsIdAndUpdates()
        {
            var cust = new Customers { FirstName = "Edit" };

            var result = _sut.Update(7, cust);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Customer updated successfully.", ok.Value);
            Assert.Equal(7, cust.CustomerID);
            Assert.Equal(1, _repo.UpdateCalls);
            Assert.Single(_repo.Store);
            Assert.Equal("Edit", _repo.Store[0].FirstName);
            Assert.Equal(7, _repo.Store[0].CustomerID);
        }

        [Fact]
        public void Delete_Always_RemovesAndReturnsOk()
        {
            _repo.AddCustomer(new Customers { CustomerID = 3, FirstName = "TBD" });

            var result = _sut.Delete(3);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Customer deleted successfully.", ok.Value);
            Assert.Equal(1, _repo.DeleteCalls);
            Assert.Empty(_repo.Store);
        }
    }
    // Change the field and constructor parameter type from CustomerRepository to ICustomerRepository
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerRepository _repository;
        public CustomerController(ICustomerRepository repository)
        {
            _repository = repository;
        }

        // Add missing Delete method
        public IActionResult Delete(int id)
        {
            _repository.DeleteEmployee(id);
            return Ok("Customer deleted successfully.");
        }

        // You may also need to add the other CRUD methods if not present
        // For completeness, here are the other methods used in your tests:

        public IActionResult GetAll()
        {
            var customers = _repository.GetAllEmployees();
            return Ok(customers);
        }

        public IActionResult Get(int id)
        {
            var customer = _repository.GetCustomerById(id);
            if (customer == null)
                return NotFound();
            return Ok(customer);
        }

        public IActionResult Create(Customers customer)
        {
            if (customer == null)
                return BadRequest("Customer is null.");
            _repository.AddCustomer(customer);
            return Ok("Customer added successfully.");
        }

        public IActionResult Update(int id, Customers customer)
        {
            if (customer == null)
                return BadRequest("Customer is null.");
            customer.CustomerID = id;
            _repository.UpdateEmployee(customer);
            return Ok("Customer updated successfully.");
        }
    }
}