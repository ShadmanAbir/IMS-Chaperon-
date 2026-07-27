class SearchableDropdown {
    constructor(inputElement, selectElement, searchUrl, options = {}) {
        this.inputElement = inputElement;
        this.selectElement = selectElement;
        this.searchUrl = searchUrl;
        this.options = {
            minLength: options.minLength || 2,
            delay: options.delay || 300,
            placeholder: options.placeholder || 'Search...',
            ...options
        };
        
        this.searchTimeout = null;
        this.dropdown = null;
        this.results = [];
        this.selectedIndex = -1;
        
        this.init();
    }
    
    init() {
        // Create dropdown container
        this.createDropdown();
        
        // Add event listeners
        this.inputElement.addEventListener('input', (e) => this.handleInput(e));
        this.inputElement.addEventListener('focus', () => this.showDropdown());
        this.inputElement.addEventListener('blur', () => {
            // Delay hiding to allow click on dropdown items
            setTimeout(() => this.hideDropdown(), 200);
        });
        this.inputElement.addEventListener('keydown', (e) => this.handleKeydown(e));
        
        // Hide original select
        this.selectElement.classList.add('d-none');
        
        // Set placeholder
        this.inputElement.placeholder = this.options.placeholder;
    }
    
    createDropdown() {
        this.dropdown = document.createElement('div');
        this.dropdown.className = 'searchable-dropdown';
        this.dropdown.style.cssText = `
            position: absolute;
            top: 100%;
            left: 0;
            right: 0;
            background: white;
            border: 1px solid #ced4da;
            border-radius: 0.25rem;
            box-shadow: 0 0.5rem 1rem rgba(0,0,0,0.15);
            z-index: 1000;
            max-height: 200px;
            overflow-y: auto;
            display: none;
        `;
        
        // Insert after input element
        this.inputElement.parentNode.style.position = 'relative';
        this.inputElement.parentNode.appendChild(this.dropdown);
    }
    
    handleInput(e) {
        const searchTerm = e.target.value.trim();
        
        // Clear previous timeout
        clearTimeout(this.searchTimeout);
        
        if (searchTerm.length >= this.options.minLength) {
            // Set new timeout
            this.searchTimeout = setTimeout(() => {
                this.search(searchTerm);
            }, this.options.delay);
        } else if (searchTerm.length === 0) {
            this.resetToAllOptions();
        }
    }
    
    async search(searchTerm) {
        try {
            const response = await fetch(`${this.searchUrl}?term=${encodeURIComponent(searchTerm)}`);
            const data = await response.json();
            
            if (data.success) {
                this.results = data.data;
                this.renderResults();
                this.showDropdown();
            }
        } catch (error) {
            console.error('Search error:', error);
        }
    }
    
    renderResults() {
        this.dropdown.innerHTML = '';
        
        if (this.results.length === 0) {
            this.dropdown.innerHTML = '<div class="no-results" style="padding: 12px; text-align: center; color: #6c757d;">No results found</div>';
            return;
        }
        
        this.results.forEach((item, index) => {
            const optionElement = document.createElement('div');
            optionElement.className = 'dropdown-option';
            optionElement.style.cssText = `
                padding: 8px 12px;
                cursor: pointer;
                border-bottom: 1px solid #eee;
            `;
            optionElement.textContent = item.text;
            optionElement.dataset.value = item.id;
            optionElement.dataset.index = index;
            
            optionElement.addEventListener('mouseenter', () => {
                this.selectOption(index);
            });
            
            optionElement.addEventListener('click', () => {
                this.selectItem(item);
            });
            
            this.dropdown.appendChild(optionElement);
        });
    }
    
    selectOption(index) {
        // Remove previous selection
        const previousSelected = this.dropdown.querySelector('.selected');
        if (previousSelected) {
            previousSelected.classList.remove('selected');
            previousSelected.style.backgroundColor = '';
            previousSelected.style.color = '';
        }
        
        // Select new option
        const options = this.dropdown.querySelectorAll('.dropdown-option');
        if (index >= 0 && index < options.length) {
            const selectedOption = options[index];
            selectedOption.classList.add('selected');
            selectedOption.style.backgroundColor = '#007bff';
            selectedOption.style.color = 'white';
            this.selectedIndex = index;
        }
    }
    
    selectItem(item) {
        this.inputElement.value = item.text;
        this.selectElement.value = item.id;
        this.hideDropdown();
        
        // Trigger change event
        this.selectElement.dispatchEvent(new Event('change', { bubbles: true }));
    }
    
    resetToAllOptions() {
        const currentSelected = this.selectElement.value;
        
        // Clear existing options except the first one
        while (this.selectElement.options.length > 1) {
            this.selectElement.remove(1);
        }
        
        // Add original options
        const allOptions = Array.from(document.querySelectorAll(`#${this.selectElement.id} option[value]`));
        allOptions.forEach(option => {
            if (option.value) {
                const newOption = document.createElement('option');
                newOption.value = option.value;
                newOption.textContent = option.textContent;
                this.selectElement.appendChild(newOption);
            }
        });
        
        // Restore selection
        this.selectElement.value = currentSelected;
        this.hideDropdown();
    }
    
    handleKeydown(e) {
        switch (e.key) {
            case 'ArrowDown':
                e.preventDefault();
                this.selectedIndex = Math.min(this.selectedIndex + 1, this.results.length - 1);
                this.selectOption(this.selectedIndex);
                break;
            case 'ArrowUp':
                e.preventDefault();
                this.selectedIndex = Math.max(this.selectedIndex - 1, 0);
                this.selectOption(this.selectedIndex);
                break;
            case 'Enter':
                e.preventDefault();
                if (this.selectedIndex >= 0 && this.selectedIndex < this.results.length) {
                    this.selectItem(this.results[this.selectedIndex]);
                }
                break;
            case 'Escape':
                this.hideDropdown();
                break;
        }
    }
    
    showDropdown() {
        this.dropdown.style.display = 'block';
    }
    
    hideDropdown() {
        this.dropdown.style.display = 'none';
        this.selectedIndex = -1;
    }
}

// Initialize searchable dropdowns
function initSearchableDropdown(inputId, selectId, searchUrl, options = {}) {
    const inputElement = document.getElementById(inputId);
    const selectElement = document.getElementById(selectId);
    
    if (inputElement && selectElement) {
        return new SearchableDropdown(inputElement, selectElement, searchUrl, options);
    }
    
    return null;
}

// Make it available globally
window.SearchableDropdown = SearchableDropdown;
window.initSearchableDropdown = initSearchableDropdown;