(() => {
	const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
	const canAnimate = () => !reducedMotion.matches && typeof Element.prototype.animate === 'function';

	// Bildet man trykker på får samme navn som hovedbildet på produktsiden, så nettleseren lar det gli over.
	const photoTransitionName = 'product-photo';
	let transitionImage = null;
	document.addEventListener('click', event => {
		const link = event.target.closest('.product-card a, .hero-visual a, .hero-scene');
		if (!link || event.defaultPrevented || event.ctrlKey || event.metaKey || event.shiftKey) return;
		const image = link.closest('.product-card, .hero-visual, .hero-scene')?.querySelector('img');
		if (!image) return;
		const mainImage = document.querySelector('[data-gallery-main]');
		if (mainImage) mainImage.style.viewTransitionName = 'none';
		if (transitionImage) transitionImage.style.viewTransitionName = '';
		image.style.viewTransitionName = photoTransitionName;
		transitionImage = image;
	});
	window.addEventListener('pageshow', event => {
		if (!event.persisted) return;
		if (transitionImage) transitionImage.style.viewTransitionName = '';
		document.querySelector('[data-gallery-main]')?.style.removeProperty('view-transition-name');
		transitionImage = null;
	});

	// På forsiden er menyen gjennomsiktig over toppbildet til man ruller.
	const topbar = document.querySelector('.topbar');
	if (topbar && document.querySelector('.store-hero')) {
		const syncTopbar = () => topbar.classList.toggle('is-over-hero', window.scrollY < 60);
		syncTopbar();
		window.addEventListener('scroll', syncTopbar, { passive: true });
	}

	const useImageFallback = image => {
		if (!(image instanceof HTMLImageElement) || !image.dataset.fallbackSrc || image.dataset.imageFallbackApplied === 'true') return;
		image.dataset.imageFallbackApplied = 'true';
		image.src = image.dataset.fallbackSrc;
	};

	document.addEventListener('error', event => useImageFallback(event.target), true);
	document.querySelectorAll('img[data-fallback-src]').forEach(image => {
		if (image.complete && image.naturalWidth === 0) useImageFallback(image);
	});

	document.querySelectorAll('.action-toast').forEach(toast => {
		const dismiss = () => toast.remove();
		toast.querySelector('.toast-close')?.addEventListener('click', dismiss);
		window.setTimeout(dismiss, 5000);
	});

	document.querySelectorAll('.detail-stepper').forEach(stepper => {
		const input = stepper.querySelector('input');
		const buttons = [...stepper.querySelectorAll('[data-step]')];
		const min = Number(input.min) || 1;
		const max = Number(input.max) || 10;
		const sync = () => {
			const value = Math.min(max, Math.max(min, Number.parseInt(input.value, 10) || min));
			input.value = value.toString();
			buttons.forEach(button => button.disabled = Number(button.dataset.step) < 0 ? value <= min : value >= max);
		};
		buttons.forEach(button => button.addEventListener('click', () => {
			input.value = ((Number.parseInt(input.value, 10) || min) + Number(button.dataset.step)).toString();
			sync();
		}));
		input.addEventListener('change', sync);
		sync();
	});

	const selectGalleryImage = thumbnail => {
		const gallery = thumbnail.closest('[data-product-gallery]');
		const mainImage = gallery?.querySelector('[data-gallery-main]');
		if (!gallery || !mainImage) return;

		delete mainImage.dataset.imageFallbackApplied;
		mainImage.src = thumbnail.dataset.galleryImage;
		mainImage.alt = thumbnail.dataset.galleryAlt || mainImage.alt;
		gallery.querySelectorAll('[data-gallery-thumbnail]').forEach(button => {
			button.setAttribute('aria-pressed', button === thumbnail ? 'true' : 'false');
		});
	};

	document.addEventListener('click', event => {
		const thumbnail = event.target.closest('[data-gallery-thumbnail]');
		if (thumbnail) selectGalleryImage(thumbnail);
	});

	document.addEventListener('keydown', event => {
		const thumbnail = event.target.closest('[data-gallery-thumbnail]');
		if (!thumbnail || !['ArrowLeft', 'ArrowRight'].includes(event.key)) return;

		const gallery = thumbnail.closest('[data-product-gallery]');
		if (!gallery) return;
		const thumbnails = [...gallery.querySelectorAll('[data-gallery-thumbnail]')];
		const currentIndex = thumbnails.indexOf(thumbnail);
		const direction = event.key === 'ArrowRight' ? 1 : -1;
		const nextIndex = (currentIndex + direction + thumbnails.length) % thumbnails.length;
		event.preventDefault();
		thumbnails[nextIndex].focus();
		selectGalleryImage(thumbnails[nextIndex]);
	});

	// Søk i menyen setter markøren rett i feltet.
	const focusSearch = () => {
		if (window.location.hash === '#product-search') document.querySelector('#product-search')?.focus();
	};
	document.querySelector('.mobile-search-link')?.addEventListener('click', event => {
		const input = document.querySelector('#product-search');
		if (!input) return;
		event.preventDefault();
		input.focus();
	});
	focusSearch();

	const detailBuyForm = document.querySelector('#detail-buy-form');
	const stickyAction = document.querySelector('[data-sticky-action]');
	const siteFooter = document.querySelector('.site-footer');
	if (detailBuyForm && stickyAction) {
		let hasPassedBuyForm = false;
		const defaultStickyBottom = Number.parseFloat(getComputedStyle(stickyAction).bottom) || 16;
		const updateStickyAction = () => {
			const bounds = detailBuyForm.getBoundingClientRect();
			const footerBounds = siteFooter?.getBoundingClientRect();
			const stickyButton = stickyAction.querySelector('button');
			const stickyHeight = stickyButton?.offsetHeight || 52;
			const stickyTop = window.innerHeight - defaultStickyBottom - stickyHeight;
			if (bounds.bottom <= 0) hasPassedBuyForm = true;
			else if (bounds.top >= window.innerHeight) hasPassedBuyForm = false;
			const footerVisible = footerBounds && footerBounds.top < window.innerHeight && footerBounds.bottom > 0;
			const footerOverlapsAction = footerVisible && footerBounds.top < stickyTop;
			if (footerOverlapsAction) {
				stickyAction.style.bottom = `${window.innerHeight - footerBounds.top + 12}px`;
			} else {
				stickyAction.style.removeProperty('bottom');
			}
			const footerTooClose = footerVisible && footerBounds.top < stickyHeight + 32;
			stickyAction.hidden = !hasPassedBuyForm || bounds.bottom > 0 || footerTooClose;
		};
		updateStickyAction();
		window.addEventListener('scroll', updateStickyAction, { passive: true });
		window.addEventListener('resize', updateStickyAction);

		if ('IntersectionObserver' in window) {
			const buyFormObserver = new IntersectionObserver(updateStickyAction, { threshold: 0.1 });
			buyFormObserver.observe(detailBuyForm);
		}

		stickyAction.querySelector('button')?.addEventListener('click', () => detailBuyForm.requestSubmit());
	}

	const cards = [...document.querySelectorAll('#collection .product-card')];
	const originalCardOrder = new Map(cards.map((card, index) => [card, index]));
	const catalogHeader = document.querySelector('#new-arrivals');
	const catalogTitle = catalogHeader?.querySelector('h2');
	const catalogCount = document.querySelector('.catalog-count');
	const productGrid = document.querySelector('#collection');
	const sortSelect = document.querySelector('#product-sort');
	const filterTitles = { all: 'Alle produkter', new: 'Nyheter', sale: 'Tilbud' };
	const tabs = [...document.querySelectorAll('.category-tab')];
	const filterTabs = [...document.querySelectorAll('.filter-tab')];
	const productFilterLinks = [...document.querySelectorAll('[data-product-filter]')];
	const search = document.querySelector('#product-search');
	const searchWrapper = document.querySelector('#catalog-search');
	const suggestionPanel = document.querySelector('#product-suggestion-panel');
	const emptyState = document.querySelector('.no-results');
	const suggestionList = document.querySelector('#product-suggestions');
	const showAllButton = document.querySelector('#product-suggestion-all');
	const resetCatalogButton = document.querySelector('.reset-catalog');
	let activeSuggestionIndex = -1;
	const showCartToast = message => {
		document.querySelector('.ajax-cart-toast')?.remove();
		const toast = document.createElement('div');
		toast.className = 'alert alert-success action-toast ajax-cart-toast';
		toast.setAttribute('role', 'status');
		toast.innerHTML = '<span class="feedback-icon" aria-hidden="true">✓</span><span></span><button class="toast-close" type="button" aria-label="Lukk melding">×</button>';
		toast.querySelector('span:nth-child(2)').textContent = message;
		document.body.appendChild(toast);
		const dismiss = () => toast.remove();
		toast.querySelector('.toast-close')?.addEventListener('click', dismiss);
		window.setTimeout(dismiss, 3000);
	};

	let selectedCategory = 'all';
	let selectedFilter = 'all';
	let searchHistoryTimer;
	if (!cards.length) return;
	const validCategories = new Set(tabs.map(tab => tab.dataset.category).filter(Boolean));
	const validFilters = new Set(['all', 'new', 'sale']);
	const categoryFromUrl = value => validCategories.has(value) ? value : 'all';
	const filterFromUrl = value => validFilters.has(value) ? value : 'all';

	const readUrlState = () => {
		const params = new URLSearchParams(window.location.search);
		let category = categoryFromUrl(params.get('category'));
		let filter = filterFromUrl(params.get('filter'));
		const term = params.get('q') || '';
		if (!params.has('filter') && !params.has('category') && !params.has('q')) {
			if (window.location.hash === '#new-arrivals') filter = 'new';
			if (window.location.hash === '#offers') filter = 'sale';
		}
		return { category, filter, term };
	};

	const updateUrl = (method = 'pushState') => {
		const url = new URL(window.location.href);
		if (selectedCategory === 'all') url.searchParams.delete('category');
		else url.searchParams.set('category', selectedCategory);
		if (selectedFilter === 'all') url.searchParams.delete('filter');
		else url.searchParams.set('filter', selectedFilter);
		const term = (search?.value || '').trim();
		if (term) url.searchParams.set('q', term);
		else url.searchParams.delete('q');
		if (url.href !== window.location.href) window.history[method]({}, '', url);
	};

	const setPressed = (button, selected) => {
		button.classList.toggle('active', selected);
		button.setAttribute('aria-pressed', String(selected));
	};
	const syncCategoryButtons = () => {
		tabs.forEach(tab => setPressed(tab, selectedFilter === 'all' && tab.dataset.category === selectedCategory));
		filterTabs.forEach(tab => setPressed(tab, tab.dataset.productFilter === selectedFilter));
	};

	const restoreUrlState = () => {
		const state = readUrlState();
		selectedCategory = state.category;
		selectedFilter = selectedCategory === 'all' ? state.filter : 'all';
		if (search) search.value = state.term;
		syncCategoryButtons();
		closeSuggestions();
		updateProducts();
		updateUrl('replaceState');
	};

	const getMatchingCards = () => {
		const term = (search?.value || '').trim().toLowerCase();
		return cards.filter(card => {
			const matchesCategory = selectedCategory === 'all' || card.dataset.category === selectedCategory;
			const matchesFilter = selectedFilter === 'all'
				|| (selectedFilter === 'new' && card.dataset.badge === 'Ny')
				|| (selectedFilter === 'sale' && card.dataset.sale === 'true');
			const matchesSearch = !term || (card.dataset.search || '').toLowerCase().includes(term);
			return matchesCategory && matchesFilter && matchesSearch;
		});
	};

	const closeSuggestions = () => {
		if (suggestionPanel) suggestionPanel.hidden = true;
		if (suggestionList) suggestionList.replaceChildren();
		if (showAllButton) showAllButton.hidden = true;
		search?.setAttribute('aria-expanded', 'false');
		search?.removeAttribute('aria-activedescendant');
		activeSuggestionIndex = -1;
	};

	const setActiveSuggestion = index => {
		if (!suggestionList || !search) return;
		const options = [...suggestionList.querySelectorAll('[role="option"]')];
		activeSuggestionIndex = index;
		options.forEach((option, optionIndex) => option.setAttribute('aria-selected', optionIndex === index ? 'true' : 'false'));
		const activeOption = options[index];
		if (activeOption) search.setAttribute('aria-activedescendant', activeOption.id);
		else search.removeAttribute('aria-activedescendant');
	};

	const showSuggestions = () => {
		if (!search || !suggestionList || !suggestionPanel || !showAllButton) return;
		const term = search.value.trim();
		if (!term) {
			closeSuggestions();
			return;
		}

		const suggestions = getMatchingCards().slice(0, 5);
		suggestionList.replaceChildren();
		activeSuggestionIndex = -1;
		search.removeAttribute('aria-activedescendant');
		suggestions.forEach((card, index) => {
			const option = document.createElement('li');
			option.className = 'product-suggestion';
			option.id = `product-suggestion-${index}`;
			option.role = 'option';
			option.tabIndex = -1;
			option.setAttribute('aria-selected', 'false');
			option.dataset.href = card.querySelector('.product-image-wrap a')?.href || card.querySelector('h3 a')?.href || '#collection';
			const title = document.createElement('strong');
			title.textContent = card.querySelector('h3')?.textContent.trim() || '';
			const detail = document.createElement('span');
			detail.textContent = `${card.dataset.category} · ${card.querySelector('.price-stack strong')?.textContent.replace('Nåpris', '').trim() || ''}`;
			option.setAttribute('aria-label', `${title.textContent}, ${detail.textContent}`);
			option.append(title, detail);
			option.addEventListener('pointermove', () => setActiveSuggestion(index));
			option.addEventListener('click', () => {
				const href = option.dataset.href;
				closeSuggestions();
				if (href) window.location.assign(href);
			});
			suggestionList.appendChild(option);
		});

		showAllButton.textContent = suggestions.length
			? `Vis alle ${getMatchingCards().length} søketreff`
			: 'Ingen forslag – vis resultatene nedenfor';
		showAllButton.hidden = false;
		suggestionPanel.hidden = false;
		search.setAttribute('aria-expanded', 'true');
	};

	showAllButton?.addEventListener('click', () => {
		closeSuggestions();
		catalogHeader?.scrollIntoView({ behavior: 'smooth' });
		productGrid?.focus({ preventScroll: true });
	});
	suggestionPanel?.addEventListener('keydown', event => {
		if (event.key !== 'Escape') return;
		event.preventDefault();
		closeSuggestions();
		search?.focus({ preventScroll: true });
	});
	searchWrapper?.addEventListener('focusout', event => {
		if (!searchWrapper.contains(event.relatedTarget)) closeSuggestions();
	});

	// Kortene glir til sin nye plass når utvalget endres. Selve endringen skjer med en gang.
	const measureCards = () => new Map(cards.filter(card => !card.hidden).map(card => [card, card.getBoundingClientRect()]));
	const animateCards = before => {
		cards.forEach(card => card.getAnimations().forEach(animation => animation.cancel()));
		cards.filter(card => !card.hidden).forEach(card => {
			const to = card.getBoundingClientRect();
			if (to.top > window.innerHeight || to.bottom < 0) return;
			const from = before.get(card);
			if (!from || Math.abs(from.width - to.width) > 1) {
				card.animate([{ opacity: 0, transform: 'scale(0.94)' }, { opacity: 1, transform: 'none' }], { duration: 300, easing: 'ease-out' });
			} else if (from.left !== to.left || from.top !== to.top) {
				card.animate([{ transform: `translate(${from.left - to.left}px, ${from.top - to.top}px)` }, { transform: 'none' }], { duration: 420, easing: 'cubic-bezier(0.22, 1, 0.36, 1)' });
			}
		});
	};
	let catalogReady = false;

	const updateProducts = () => {
		const before = catalogReady && canAnimate() ? measureCards() : null;
		catalogReady = true;
		const term = (search?.value || '').trim().toLowerCase();
		const sortOrder = sortSelect?.value || 'default';
		const matchingCards = getMatchingCards();
		const matchingSet = new Set(matchingCards);
		const visible = matchingCards.length;

		cards.forEach(card => {
			card.hidden = !matchingSet.has(card);
		});

		if (productGrid) {
			const sortedCards = [...cards].sort((first, second) => {
				if (sortOrder === 'default') return originalCardOrder.get(first) - originalCardOrder.get(second);
				const direction = sortOrder === 'price-ascending' ? 1 : -1;
				return direction * (Number(first.dataset.price) - Number(second.dataset.price));
			});
			sortedCards.forEach(card => productGrid.appendChild(card));
		}

		if (emptyState) emptyState.hidden = visible !== 0;
		// Den store første varen vises bare når hele utvalget ligger i anbefalt rekkefølge.
		productGrid?.classList.toggle('is-curated', visible === cards.length && sortOrder === 'default');
		if (catalogTitle) catalogTitle.textContent = selectedCategory !== 'all' ? selectedCategory : filterTitles[selectedFilter] || filterTitles.all;
		if (catalogCount) catalogCount.textContent = `${visible} ${visible === 1 ? 'vare' : 'varer'}`;
		if (before) animateCards(before);
	};

	tabs.forEach(tab => tab.addEventListener('click', () => {
		selectedFilter = 'all';
		selectedCategory = tab.dataset.category || 'all';
		syncCategoryButtons();
		updateProducts();
		closeSuggestions();
		updateUrl();
	}));

	document.querySelectorAll('[data-category-link]').forEach(link => link.addEventListener('click', event => {
		const tab = tabs.find(item => item.dataset.category === link.dataset.categoryLink);
		if (!tab || event.ctrlKey || event.metaKey || event.shiftKey) return;
		event.preventDefault();
		if (search) search.value = '';
		tab.click();
		catalogHeader?.scrollIntoView({ behavior: canAnimate() ? 'smooth' : 'auto' });
	}));

	search?.addEventListener('input', updateProducts);
	search?.addEventListener('input', showSuggestions);
	search?.addEventListener('input', () => {
		window.clearTimeout(searchHistoryTimer);
		searchHistoryTimer = window.setTimeout(() => updateUrl(), 350);
	});
	search?.addEventListener('focus', showSuggestions);
	search?.addEventListener('keydown', event => {
		if (suggestionPanel?.hidden) {
			if (event.key === 'Escape') closeSuggestions();
			return;
		}

		const options = [...suggestionList.querySelectorAll('[role="option"]')];
		if (event.key === 'ArrowDown' && options.length) {
			event.preventDefault();
			activeSuggestionIndex = (activeSuggestionIndex + 1) % options.length;
		} else if (event.key === 'ArrowUp' && options.length) {
			event.preventDefault();
			activeSuggestionIndex = activeSuggestionIndex <= 0 ? options.length - 1 : activeSuggestionIndex - 1;
		} else if (event.key === 'Enter' && activeSuggestionIndex >= 0) {
			event.preventDefault();
			const activeOption = options[activeSuggestionIndex];
			if (activeOption?.dataset.href) window.location.assign(activeOption.dataset.href);
			return;
		} else if (event.key === 'Escape') {
			event.preventDefault();
			closeSuggestions();
			return;
		} else {
			return;
		}

		setActiveSuggestion(activeSuggestionIndex);
		options[activeSuggestionIndex]?.scrollIntoView({ block: 'nearest' });
	});
	document.addEventListener('click', event => {
		if (!event.target.closest('.search-field-wrap')) closeSuggestions();
	});
	resetCatalogButton?.addEventListener('click', () => {
		search.value = '';
		sortSelect.value = 'default';
		selectedCategory = 'all';
		selectedFilter = 'all';
		syncCategoryButtons();
		closeSuggestions();
		updateProducts();
		updateUrl();
		catalogHeader?.scrollIntoView({ behavior: 'smooth' });
		search.focus({ preventScroll: true });
	});
	sortSelect?.addEventListener('change', updateProducts);

	const applyProductFilter = filter => {
		selectedFilter = filter || 'all';
		selectedCategory = 'all';
		syncCategoryButtons();
		updateProducts();
		closeSuggestions();
		updateUrl();
	};

	productFilterLinks.forEach(link => link.addEventListener('click', event => {
		event.preventDefault();
		if (!link.classList.contains('filter-tab')) catalogHeader?.scrollIntoView({ behavior: 'smooth' });
		applyProductFilter(link.dataset.productFilter);
	}));

	restoreUrlState();
	window.addEventListener('popstate', restoreUrlState);
	if (window.location.hash === '#new-arrivals' || window.location.hash === '#offers')
		catalogHeader?.scrollIntoView();

	document.querySelectorAll('.cart-quantity-form').forEach(form => form.addEventListener('submit', async event => {
		event.preventDefault();
		const control = form.closest('.quantity-control');
		const quantityValue = control?.querySelector('.quantity-value');
		const removeForm = control?.querySelector('.remove-form');
		const submitButton = form.querySelector('button');
		if (!control || !quantityValue || !removeForm || !submitButton) return;

		const isRemove = form.classList.contains('remove-form');
		const currentQuantity = Number.parseInt(quantityValue.textContent || '0', 10) || 0;
		submitButton.disabled = true;

		try {
			const response = await fetch(form.action, {
				method: 'POST',
				body: new FormData(form),
				headers: { 'X-Requested-With': 'XMLHttpRequest' }
			});
			if (!response.ok) throw new Error('Cart update failed');

			const result = await response.json();
			const nextQuantity = Number.isInteger(result.quantity)
				? result.quantity
				: Math.max(0, currentQuantity + (isRemove ? -1 : 1));
			quantityValue.textContent = nextQuantity.toString();
			quantityValue.hidden = nextQuantity === 0;
			removeForm.hidden = nextQuantity === 0;
			control.classList.toggle('has-quantity', nextQuantity > 0);
			if (Number.isInteger(result.cartCount)) {
				document.querySelectorAll('.nav-badge').forEach(cartBadge => {
					cartBadge.textContent = result.cartCount.toString();
				});
				const mobileCartLink = document.querySelector('.mobile-cart-link');
				if (mobileCartLink) {
					const itemLabel = result.cartCount === 1 ? 'vare' : 'varer';
					mobileCartLink.setAttribute('aria-label', `Gå til handlekurven, ${result.cartCount} ${itemLabel} i kurven`);
				}
			}
			showCartToast(isRemove ? (nextQuantity === 0 ? 'Produktet er fjernet fra handlekurven.' : 'Antallet er oppdatert.') : 'Produktet er lagt i handlekurven.');
		} catch {
			window.location.reload();
		} finally {
			submitButton.disabled = false;
		}
	}));
})();
