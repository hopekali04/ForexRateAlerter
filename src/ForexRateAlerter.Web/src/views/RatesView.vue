<template>
  <div class="min-h-full bg-blueprint-bg">
    <div class="p-4 md:px-6 md:py-8 mx-auto max-w-7xl lg:px-8">
      <!-- Header Section -->
      <div class="mb-4 md:mb-8">
        <div class="flex items-center justify-between gap-4">
          <div>
            <h1 class="text-2xl md:text-3xl font-bold tracking-tight text-blueprint-text">
              Exchange Rates
            </h1>
            <p class="mt-1 text-xs md:text-sm text-blueprint-text-secondary">
              Updated hourly<template v-if="lastUpdateTime"> · last update {{ formatDate(lastUpdateTime) }}</template>
            </p>
          </div>
          <div class="flex-shrink-0">
            <button
              @click="refreshAllRates"
              :disabled="isRefreshing"
              class="inline-flex items-center justify-center min-h-[44px] px-4 text-sm font-semibold text-blueprint-text bg-blueprint-surface border border-solid border-blueprint-border hover:bg-blueprint-bg transition-colors duration-200 disabled:opacity-50 disabled:cursor-not-allowed touch-manipulation"
            >
              <svg 
                class="w-4 h-4 mr-2" 
                :class="{ 'animate-spin': isRefreshing }"
                fill="none" 
                stroke="currentColor" 
                viewBox="0 0 24 24"
              >
                <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15"/>
              </svg>
              {{ isRefreshing ? 'Refreshing...' : 'Refresh' }}
            </button>
          </div>
        </div>
      </div>

      <!-- Market Overview -->
      <dl class="grid grid-cols-4 gap-px mb-4 md:mb-8 bg-blueprint-border border border-blueprint-border">
        <div v-for="stat in marketStats" :key="stat.label" class="bg-blueprint-surface p-3 md:p-5">
          <dt class="text-xs font-sans font-medium text-blueprint-text-secondary">{{ stat.label }}</dt>
          <dd class="text-xl md:text-2xl font-mono font-bold mt-1" :class="stat.color">{{ stat.value }}</dd>
        </div>
      </dl>

      <!-- Filters and Search -->
      <div class="bg-blueprint-surface border border-solid border-blueprint-border p-3 md:p-4 mb-4 md:mb-6">
        <div class="grid grid-cols-2 gap-3 lg:flex lg:flex-row lg:items-center lg:gap-4">
          <!-- Search Input -->
          <div class="col-span-2 flex-1">
            <div class="relative">
              <div class="absolute inset-y-0 left-0 flex items-center pl-3 pointer-events-none">
                <svg class="w-4 h-4 text-blueprint-text-secondary" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"/>
                </svg>
              </div>
              <input
                v-model="searchQuery"
                type="text"
                aria-label="Search currency pairs"
                placeholder="Search, e.g. USD/MWK"
                class="block w-full min-h-[44px] pl-10 pr-4 py-2 font-mono text-base md:text-sm text-blueprint-text placeholder-blueprint-text-secondary bg-blueprint-surface border border-solid border-blueprint-border focus:outline-none focus:border-blueprint-primary transition-all duration-200"
              />
            </div>
          </div>

          <!-- Base Currency Filter -->
          <div class="flex items-center gap-2">
            <label for="rates-base" class="text-xs font-sans font-medium text-blueprint-text-secondary whitespace-nowrap">From</label>
            <select 
              id="rates-base"
              v-model="selectedBaseCurrency"
              class="flex-1 min-w-0 min-h-[44px] bg-blueprint-surface border border-solid border-blueprint-border text-blueprint-text text-base md:text-sm pl-3 pr-8 py-2 focus:outline-none focus:border-blueprint-primary"
            >
              <option value="">All</option>
              <option v-for="currency in SUPPORTED_CURRENCIES" :key="currency" :value="currency">
                {{ currency }}
              </option>
            </select>
          </div>

          <!-- View Mode Selector (phones always get the list) -->
          <div class="hidden md:flex items-center gap-2 order-last lg:order-none">
            <label class="text-xs font-sans font-medium text-blueprint-text-secondary uppercase tracking-wide whitespace-nowrap">View:</label>
            <div class="flex border border-solid border-blueprint-border">
              <button
                @click="viewMode = 'grid'"
                aria-label="Grid view"
                :class="[
                  'px-3 py-2 text-xs font-medium transition-colors',
                  viewMode === 'grid' 
                    ? 'bg-blueprint-primary text-white' 
                    : 'bg-blueprint-surface text-blueprint-text hover:bg-blueprint-bg'
                ]"
              >
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M4 6a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2H6a2 2 0 01-2-2V6zM14 6a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2h-2a2 2 0 01-2-2V6zM4 16a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2H6a2 2 0 01-2-2v-2zM14 16a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2h-2a2 2 0 01-2-2v-2z"/>
                </svg>
              </button>
              <button
                @click="viewMode = 'table'"
                aria-label="Table view"
                :class="[
                  'px-3 py-2 text-xs font-medium transition-colors',
                  viewMode === 'table' 
                    ? 'bg-blueprint-primary text-white' 
                    : 'bg-blueprint-surface text-blueprint-text hover:bg-blueprint-bg'
                ]"
              >
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M4 6h16M4 10h16M4 14h16M4 18h16"/>
                </svg>
              </button>
            </div>
          </div>

          <!-- Sort Selector -->
          <div class="flex items-center gap-2">
            <label for="rates-sort" class="text-xs font-sans font-medium text-blueprint-text-secondary whitespace-nowrap">Sort</label>
            <select 
              id="rates-sort"
              v-model="sortBy"
              class="flex-1 min-w-0 min-h-[44px] bg-blueprint-surface border border-solid border-blueprint-border text-blueprint-text text-base md:text-sm pl-3 pr-8 py-2 focus:outline-none focus:border-blueprint-primary"
            >
              <option value="pair">Pair</option>
              <option value="change">Biggest move</option>
            </select>
          </div>
        </div>
      </div>

      <!-- Loading State -->
      <div v-if="isLoading" class="flex items-center justify-center py-20">
        <div class="text-center">
          <div class="inline-block h-12 w-12 animate-spin border-4 border-blueprint-primary border-r-transparent"></div>
          <p class="mt-4 text-sm font-mono text-blueprint-text-secondary">Loading exchange rates and market data...</p>
          <p class="mt-2 text-xs font-mono text-blueprint-text-secondary">This may take a moment</p>
        </div>
      </div>

      <!-- Error State -->
      <div v-else-if="error" class="bg-blueprint-surface border-2 border-blueprint-error p-8 text-center">
        <div class="text-blueprint-error text-5xl mb-4">⚠</div>
        <h3 class="text-lg font-semibold text-blueprint-text mb-2">Failed to Load Exchange Rates</h3>
        <p class="text-sm text-blueprint-text-secondary mb-6">{{ error }}</p>
        <button
          @click="fetchRates"
          class="inline-flex items-center px-6 py-2 text-sm font-semibold text-white bg-blueprint-primary border border-solid border-blueprint-border hover:bg-opacity-90 transition-colors"
        >
          Try Again
        </button>
      </div>

      <div v-else-if="filteredRates.length === 0" class="bg-blueprint-surface border border-solid border-blueprint-border p-8 text-center">
        <p class="text-sm text-blueprint-text-secondary">{{ rates.length ? 'No pairs match your search' : 'No rates have been collected yet' }}</p>
      </div>

      <template v-else>
      <!-- Phone List -->
      <ul class="md:hidden bg-blueprint-surface border border-blueprint-border divide-y divide-blueprint-border">
        <li v-for="rate in filteredRates" :key="`${rate.baseCurrency}-${rate.targetCurrency}`" class="flex items-center">
          <button
            type="button"
            class="flex-1 min-w-0 flex items-center justify-between gap-3 pl-4 pr-1 py-2.5 text-left active:bg-blueprint-bg"
            @click="openRateDetails(rate)"
          >
            <span>
              <span class="block text-sm font-mono font-bold text-blueprint-text">{{ rate.baseCurrency }}/{{ rate.targetCurrency }}</span>
              <span class="block mt-0.5 text-xs text-blueprint-text-secondary">1 {{ rate.baseCurrency }} in {{ rate.targetCurrency }}</span>
            </span>
            <span class="text-right">
              <span class="block text-sm font-mono font-semibold text-blueprint-text">{{ formatRate(rate.rate) }}</span>
              <span class="block mt-0.5 text-xs font-mono" :class="trendTextClass(rate.change24h)">{{ formatChange(rate.change24h) }}</span>
            </span>
          </button>
          <button
            type="button"
            :aria-label="`Set an alert for ${rate.baseCurrency}/${rate.targetCurrency}`"
            class="w-11 h-11 mr-1 flex-shrink-0 flex items-center justify-center text-blueprint-text-secondary active:bg-blueprint-bg"
            @click="createAlertForPair(rate.baseCurrency, rate.targetCurrency)"
          >
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9"/>
            </svg>
          </button>
        </li>
      </ul>

      <!-- Grid View -->
      <div v-if="viewMode === 'grid'" class="hidden md:grid gap-4 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
        <div
          v-for="rate in filteredRates"
          :key="`${rate.baseCurrency}-${rate.targetCurrency}`"
          @click="openRateDetails(rate)"
          class="bg-blueprint-surface border border-solid border-blueprint-border p-5 hover:border-blueprint-primary transition-all duration-200 cursor-pointer group"
        >
          <!-- Currency Pair Header -->
          <div class="flex items-center justify-between mb-4">
            <div class="flex items-center gap-2">
              <span class="text-sm font-mono font-bold text-blueprint-text">
                {{ rate.baseCurrency }}
              </span>
              <svg class="w-3 h-3 text-blueprint-text-secondary" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M9 5l7 7-7 7"/>
              </svg>
              <span class="text-sm font-mono font-bold text-blueprint-text">
                {{ rate.targetCurrency }}
              </span>
            </div>
            <div 
              v-if="rate.change24h !== undefined"
              class="text-xs font-mono px-2 py-1 border border-solid"
              :class="getRateChangeClass(rate.change24h)"
            >
              {{ formatChange(rate.change24h) }}
            </div>
          </div>

          <!-- Exchange Rate -->
          <div class="mb-3">
            <p class="text-xs font-sans text-blueprint-text-secondary uppercase tracking-wide mb-1">1 {{ rate.baseCurrency }} in {{ rate.targetCurrency }}</p>
            <p class="text-2xl font-mono font-bold text-blueprint-text">
              {{ formatRate(rate.rate) }}
            </p>
          </div>

          <!-- Additional Info -->
          <div v-if="rate.high24h && rate.low24h" class="grid grid-cols-2 gap-3 pt-3 border-t border-solid border-blueprint-border">
            <div>
              <p class="text-xs font-sans text-blueprint-text-secondary uppercase tracking-wide mb-1">24h High</p>
              <p class="text-sm font-mono font-semibold text-blueprint-text">{{ formatRate(rate.high24h) }}</p>
            </div>
            <div>
              <p class="text-xs font-sans text-blueprint-text-secondary uppercase tracking-wide mb-1">24h Low</p>
              <p class="text-sm font-mono font-semibold text-blueprint-text">{{ formatRate(rate.low24h) }}</p>
            </div>
          </div>

          <!-- Action Button (shows on hover) -->
          <div class="mt-4 pt-3 border-t border-solid border-blueprint-border opacity-0 group-hover:opacity-100 transition-opacity">
            <button 
              class="w-full text-xs font-semibold text-blueprint-primary hover:text-blueprint-text transition-colors text-center"
            >
              View Details →
            </button>
          </div>
        </div>
      </div>

      <!-- Desktop Table View -->
      <div v-else class="hidden md:block">
        <div class="bg-blueprint-surface border border-solid border-blueprint-border overflow-hidden">
          <div class="overflow-x-auto">
            <table class="w-full">
              <thead class="bg-blueprint-bg border-b border-solid border-blueprint-border">
                <tr>
                  <th class="px-4 py-3 text-left text-xs font-sans font-semibold text-blueprint-text-secondary uppercase tracking-wide">
                    Currency Pair
                  </th>
                  <th class="px-4 py-3 text-right text-xs font-sans font-semibold text-blueprint-text-secondary uppercase tracking-wide">
                    Rate
                  </th>
                  <th class="px-4 py-3 text-right text-xs font-sans font-semibold text-blueprint-text-secondary uppercase tracking-wide">
                    24h Change
                  </th>
                  <th class="px-4 py-3 text-right text-xs font-sans font-semibold text-blueprint-text-secondary uppercase tracking-wide">
                    24h High
                  </th>
                  <th class="px-4 py-3 text-right text-xs font-sans font-semibold text-blueprint-text-secondary uppercase tracking-wide">
                    24h Low
                  </th>
                  <th class="px-4 py-3 text-center text-xs font-sans font-semibold text-blueprint-text-secondary uppercase tracking-wide">
                    Actions
                  </th>
                </tr>
              </thead>
              <tbody class="divide-y divide-blueprint-border">
                <tr 
                  v-for="rate in filteredRates" 
                  :key="`${rate.baseCurrency}-${rate.targetCurrency}`"
                  class="hover:bg-blueprint-bg transition-colors cursor-pointer"
                  @click="openRateDetails(rate)"
                >
                  <td class="px-4 py-3">
                    <div class="flex items-center gap-2">
                      <span class="text-sm font-mono font-bold text-blueprint-text">
                        {{ rate.baseCurrency }}/{{ rate.targetCurrency }}
                      </span>
                    </div>
                  </td>
                  <td class="px-4 py-3 text-right">
                    <span class="text-sm font-mono font-semibold text-blueprint-text">
                      {{ formatRate(rate.rate) }}
                    </span>
                  </td>
                  <td class="px-4 py-3 text-right">
                    <div 
                      v-if="rate.change24h !== undefined"
                      class="inline-flex items-center text-xs font-mono px-2 py-1 border border-solid"
                      :class="getRateChangeClass(rate.change24h)"
                    >
                      {{ formatChange(rate.change24h) }}
                    </div>
                    <span v-else class="text-sm font-mono text-blueprint-text-secondary">N/A</span>
                  </td>
                  <td class="px-4 py-3 text-right">
                    <span v-if="rate.high24h" class="text-sm font-mono text-blueprint-text">{{ formatRate(rate.high24h) }}</span>
                    <span v-else class="text-sm font-mono text-blueprint-text-secondary">N/A</span>
                  </td>
                  <td class="px-4 py-3 text-right">
                    <span v-if="rate.low24h" class="text-sm font-mono text-blueprint-text">{{ formatRate(rate.low24h) }}</span>
                    <span v-else class="text-sm font-mono text-blueprint-text-secondary">N/A</span>
                  </td>
                  <td class="px-4 py-3">
                    <div class="flex items-center justify-center gap-2">
                      <button
                        @click.stop="createAlertForPair(rate.baseCurrency, rate.targetCurrency)"
                        class="p-2 text-blueprint-text-secondary hover:text-green-700 transition-colors"
                        title="Set alert"
                      >
                        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                          <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9"/>
                        </svg>
                      </button>
                      <button
                        @click.stop="openRateDetails(rate)"
                        class="p-2 text-blueprint-text-secondary hover:text-green-700 transition-colors"
                        title="View details"
                      >
                        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                          <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z"/>
                        </svg>
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

      </div>
      </template>

      <!-- Rate Details Modal -->
      <Teleport to="body">
        <Transition name="modal">
          <div 
            v-if="showDetailsModal && selectedRate"
            class="fixed inset-0 z-50 flex items-center justify-center p-2 sm:p-4 bg-black bg-opacity-50"
            @click.self="closeDetailsModal"
          >
            <div class="bg-blueprint-surface border-2 border-blueprint-border max-w-4xl w-full max-h-full overflow-y-auto">
              <!-- Modal Header -->
              <div class="sticky top-0 z-20 bg-blueprint-surface border-b border-solid border-blueprint-border pl-4 sm:pl-6 pr-1 sm:pr-3 py-2 flex items-center justify-between">
                <div>
                  <h2 class="text-xl font-mono font-bold text-blueprint-text">
                    {{ selectedRate.baseCurrency }}/{{ selectedRate.targetCurrency }}
                  </h2>
                  <p class="text-xs font-sans text-blueprint-text-secondary mt-1">
                    Updated {{ formatDate(selectedRate.timestamp) }}
                  </p>
                </div>
                <button
                  @click="closeDetailsModal"
                  aria-label="Close"
                  class="w-11 h-11 flex items-center justify-center text-blueprint-text-secondary hover:text-blueprint-text transition-colors"
                >
                  <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                  </svg>
                </button>
              </div>

              <!-- Modal Content -->
              <div class="p-4 sm:p-6">
                <!-- Current Rate -->
                <div class="flex items-start justify-between gap-3 mb-4">
                  <div>
                    <p class="text-sm text-blueprint-text-secondary">1 {{ selectedRate.baseCurrency }} =</p>
                    <p class="text-2xl sm:text-3xl font-mono font-bold text-blueprint-text">{{ formatRate(selectedRate.rate) }} {{ selectedRate.targetCurrency }}</p>
                  </div>
                  <div class="text-right whitespace-nowrap">
                    <p class="text-sm text-blueprint-text-secondary">in 24 hours</p>
                    <p class="text-lg sm:text-xl font-mono font-bold" :class="trendTextClass(selectedRate.change24h)">{{ formatChange(selectedRate.change24h) }}</p>
                  </div>
                </div>

                <dl class="grid grid-cols-3 gap-px mb-6 bg-blueprint-border border border-blueprint-border">
                  <div v-for="stat in rateStats" :key="stat.label" class="bg-blueprint-surface p-2 sm:p-4">
                    <dt class="text-xs text-blueprint-text-secondary">{{ stat.label }}</dt>
                    <dd class="mt-1 text-sm sm:text-lg font-mono font-bold text-blueprint-text">{{ formatRate(stat.value) }}</dd>
                  </div>
                </dl>

                <!-- Historical Chart -->
                <div class="mb-6">
                  <div class="flex items-center justify-between mb-4">
                    <h3 class="text-sm font-sans font-semibold text-blueprint-text uppercase tracking-wide">History</h3>
                    <div class="flex items-center gap-2">
                                            <select 
                        v-model="chartPeriod"
                        aria-label="Period"
                        @change="loadChartData"
                        class="min-h-[44px] bg-blueprint-surface border border-solid border-blueprint-border text-blueprint-text text-sm pl-3 pr-8 focus:outline-none focus:border-blueprint-primary"
                      >
                        <option :value="7">7 Days</option>
                        <option :value="30">30 Days</option>
                        <option :value="90">90 Days</option>
                      </select>
                    </div>
                  </div>
                  <div class="bg-blueprint-bg border border-solid border-blueprint-border p-2 sm:p-4 relative">
                    <!-- Loading Overlay -->
                    <div v-if="chartLoading" class="absolute inset-0 flex items-center justify-center bg-blueprint-bg z-10">
                      <div class="text-center">
                        <div class="inline-block h-8 w-8 animate-spin border-2 border-blueprint-primary border-r-transparent"></div>
                        <p class="mt-2 text-xs font-mono text-blueprint-text-secondary">Loading historical data...</p>
                      </div>
                    </div>
                    
                    <!-- Error Overlay -->
                    <div v-if="chartError && !chartLoading" class="absolute inset-0 flex items-center justify-center bg-blueprint-bg z-10">
                      <div class="text-center">
                        <p class="text-sm font-mono text-blueprint-error mb-4">{{ chartError }}</p>
                        <button
                          @click="loadChartData"
                          class="px-4 py-2 text-xs font-semibold text-blueprint-text bg-blueprint-surface border border-solid border-blueprint-border hover:bg-blueprint-bg transition-colors"
                        >
                          Retry
                        </button>
                      </div>
                    </div>
                    
                    <!-- Chart Canvas (always in DOM) -->
                    <div class="relative h-[220px] sm:h-[300px]">
                      <canvas ref="chartCanvas"></canvas>
                    </div>
                  </div>
                </div>

                <!-- Conversion Calculator -->
                <div class="mb-6">
                  <h3 class="text-sm font-sans font-semibold text-blueprint-text uppercase tracking-wide mb-3">Converter</h3>
                  <div class="grid grid-cols-2 gap-3">
                    <label class="text-xs text-blueprint-text-secondary">
                      {{ selectedRate.baseCurrency }}
                      <input
                        v-model.number="conversionAmount"
                        type="number"
                        inputmode="decimal"
                        min="0"
                        step="any"
                        class="mt-1 w-full min-h-[44px] px-3 font-mono text-base sm:text-sm text-blueprint-text bg-blueprint-surface border border-solid border-blueprint-border focus:outline-none focus:border-blueprint-primary"
                      />
                    </label>
                    <div class="text-xs text-blueprint-text-secondary">
                      {{ selectedRate.targetCurrency }}
                      <output class="mt-1 w-full min-h-[44px] px-3 flex items-center font-mono text-base sm:text-sm font-bold text-blueprint-text bg-blueprint-bg border border-solid border-blueprint-border overflow-x-auto">
                        {{ formatRate((Number(conversionAmount) || 0) * selectedRate.rate) }}
                      </output>
                    </div>
                  </div>
                </div>

                <!-- Action Buttons -->
                <div class="flex items-center sm:justify-end gap-3 pt-4 border-t border-solid border-blueprint-border">
                  <button
                    @click="createAlertForPair(selectedRate.baseCurrency, selectedRate.targetCurrency)"
                    class="flex-1 sm:flex-none min-h-[44px] inline-flex items-center justify-center px-6 text-sm font-semibold text-white bg-green-700 hover:bg-green-800 transition-colors"
                  >
                    <svg class="w-4 h-4 mr-2" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                      <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9"/>
                    </svg>
                    Set alert
                  </button>
                  <button
                    @click="closeDetailsModal"
                    class="flex-1 sm:flex-none min-h-[44px] px-6 text-sm font-semibold text-blueprint-text bg-blueprint-surface border border-solid border-blueprint-border hover:bg-blueprint-bg transition-colors"
                  >
                    Close
                  </button>
                </div>
              </div>
            </div>
          </div>
        </Transition>
      </Teleport>

      <!-- Toast Notification -->
      <Toast
        :message="toastMessage"
        :type="toastType"
        :show="showToast"
        @close="showToast = false"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, nextTick } from 'vue';
import { useAuthStore } from '@/stores/auth';
import { useRouter } from 'vue-router';
import { getEnrichedRates, refreshRates, getRateHistory, type ExchangeRate, type EnrichedExchangeRate } from '@/services/exchangeRateService';
import { formatChange, formatDate, formatRate, trend, trendTextClass } from '@/utils/formatters';
import { apiError } from '@/utils/apiError';
import { SUPPORTED_CURRENCIES } from '@/utils/currencies';
import Toast from '@/components/Toast.vue';
import { Chart, registerables, type ChartConfiguration } from 'chart.js';

// Register Chart.js components
Chart.register(...registerables);

// Router
const router = useRouter();
const authStore = useAuthStore();

// Use EnrichedExchangeRate from service
type EnhancedRate = EnrichedExchangeRate;

// State
const isLoading = ref(false);
const isRefreshing = ref(false);
const error = ref<string | null>(null);
const rates = ref<EnhancedRate[]>([]);
const lastUpdateTime = ref<string | null>(null);

// Filters and View
const searchQuery = ref('');
const selectedBaseCurrency = ref('');
const viewMode = ref<'grid' | 'table'>('table');
const sortBy = ref<'pair' | 'change'>('pair');

// Modal State
const showDetailsModal = ref(false);
const selectedRate = ref<EnhancedRate | null>(null);
const conversionAmount = ref<number | ''>(1);

// Chart State
const chartCanvas = ref<HTMLCanvasElement | null>(null);
const chartInstance = ref<Chart | null>(null);
const chartPeriod = ref(30);
const chartLoading = ref(false);
const chartError = ref<string | null>(null);

// Toast State
const showToast = ref(false);
const toastMessage = ref('');
const toastType = ref<'success' | 'error' | 'info'>('info');

// Use rates directly (they already have OHLC data from backend)
const enhancedRates = computed(() => rates.value);

// Filtered Rates
const filteredRates = computed(() => {
  let filtered = enhancedRates.value;

  // Filter by search query
  if (searchQuery.value) {
    const query = searchQuery.value.toUpperCase();
    filtered = filtered.filter(rate => 
      rate.baseCurrency.includes(query) || 
      rate.targetCurrency.includes(query) ||
      `${rate.baseCurrency}/${rate.targetCurrency}`.includes(query)
    );
  }

  // Filter by base currency
  if (selectedBaseCurrency.value) {
    filtered = filtered.filter(rate => rate.baseCurrency === selectedBaseCurrency.value);
  }

  // Sort
  filtered = [...filtered].sort((a, b) => {
    switch (sortBy.value) {
      case 'change':
        return Math.abs(b.change24h || 0) - Math.abs(a.change24h || 0);
      case 'pair':
      default:
        return `${a.baseCurrency}/${a.targetCurrency}`.localeCompare(`${b.baseCurrency}/${b.targetCurrency}`);
    }
  });

  return filtered;
});

// Market Statistics
const marketStats = computed(() => {
  const count = (test: (rate: EnhancedRate) => boolean) => enhancedRates.value.filter(test).length;
  return [
    { label: 'Pairs', value: enhancedRates.value.length, color: 'text-blueprint-text' },
    { label: 'Up (24h)', value: count(r => trend(r.change24h) === 'up'), color: 'text-green-700' },
    { label: 'Down (24h)', value: count(r => trend(r.change24h) === 'down'), color: 'text-red-600' },
    { label: 'Moved over 2%', value: count(r => Math.abs(r.change24h || 0) > 2), color: 'text-blueprint-text' },
  ];
});

const rateStats = computed(() => selectedRate.value ? [
  { label: '24h ago', value: selectedRate.value.open24h },
  { label: '24h low', value: selectedRate.value.low24h },
  { label: '24h high', value: selectedRate.value.high24h },
] : []);

const getRateChangeClass = (change: number | undefined) => {
  if (!change || trend(change) === 'flat') return 'border-blueprint-border text-blueprint-text-secondary bg-blueprint-surface';
  if (change > 0) return 'border-blueprint-primary text-green-700 bg-green-50';
  if (change < 0) return 'border-blueprint-error text-red-600 bg-red-50';
  return 'border-blueprint-border text-blueprint-text-secondary bg-blueprint-surface';
};

// Data Fetching with OHLC enrichment. Returns whether the rates were loaded.
const fetchRates = async (): Promise<boolean> => {
  // Keep the list on screen while it refreshes
  isLoading.value = rates.value.length === 0;
  error.value = null;
  
  try {
    const response = await getEnrichedRates();
    rates.value = response.rates;
    lastUpdateTime.value = response.rates.reduce((latest, r) => (r.timestamp > latest ? r.timestamp : latest), '') || null;
    return true;
  } catch (err) {
    console.error('Failed to fetch rates:', err);
    const message = apiError(err, 'Could not load exchange rates. Please try again.');
    if (rates.value.length === 0) error.value = message;
    else showToastMessage(message, 'error');
    return false;
  } finally {
    isLoading.value = false;
  }
};

const refreshAllRates = async () => {
  isRefreshing.value = true;
  
  try {
    // Only admins may make the server fetch new rates; for everyone else this reloads the latest ones
    if (authStore.user?.role === 'Admin') await refreshRates();
    if (await fetchRates()) showToastMessage('Showing the latest rates', 'success');
  } catch (err) {
    console.error('Failed to refresh rates:', err);
    showToastMessage(apiError(err, 'Could not fetch new rates. Please try again.'), 'error');
  } finally {
    isRefreshing.value = false;
  }
};

// Modal Functions
const openRateDetails = async (rate: EnhancedRate) => {
  selectedRate.value = rate;
  conversionAmount.value = 1;
  showDetailsModal.value = true;
  
  // Start loading chart data immediately to overlap with modal animation
  loadChartData();
};

const closeDetailsModal = () => {
  showDetailsModal.value = false;
  selectedRate.value = null;
  
  // Destroy chart instance
  if (chartInstance.value) {
    chartInstance.value.destroy();
    chartInstance.value = null;
  }
};

// Chart Functions
const loadChartData = async () => {
  if (!selectedRate.value) {
    return;
  }
  
  chartLoading.value = true;
  chartError.value = null;
  
  try {
    const response = await getRateHistory(
      selectedRate.value.baseCurrency,
      selectedRate.value.targetCurrency,
      Number(chartPeriod.value)
    );
    
    if (response.history && response.history.length > 0) {
      // Use nextTick to ensure the canvas is available in the DOM after any state changes
      await nextTick();
      
      if (chartCanvas.value) {
        renderChart(response.history);
      } else {
        chartError.value = 'Chart canvas not ready. Please try again.';
      }
    } else {
      chartError.value = 'No historical data available for this currency pair';
    }
  } catch (err) {
    console.error('Failed to load chart data:', err);
    chartError.value = apiError(err, 'Failed to load historical data');
  } finally {
    chartLoading.value = false;
  }
};

const renderChart = (history: ExchangeRate[]) => {
  if (!chartCanvas.value) {
    console.error('Canvas element not found');
    return;
  }
  
  // Destroy existing chart
  if (chartInstance.value) {
    chartInstance.value.destroy();
  }
  
  // Sort by timestamp ascending
  const sortedHistory = [...history].sort((a, b) => 
    new Date(a.timestamp).getTime() - new Date(b.timestamp).getTime()
  );
  
  // Prepare data
  const labels = sortedHistory.map(item => {
    const date = new Date(item.timestamp);
    return date.toLocaleString('en-US', { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' });
  });
  
  const rates = sortedHistory.map(item => item.rate);
  
  // Calculate min/max for better scaling
  const minRate = Math.min(...rates);
  const maxRate = Math.max(...rates);
  const padding = (maxRate - minRate) * 0.1 || maxRate * 0.05; // Fallback if no variation
  
  const config: ChartConfiguration = {
    type: 'line',
    data: {
      labels,
      datasets: [
        {
          label: 'Exchange Rate',
          data: rates,
          borderColor: '#22C55E',
          backgroundColor: 'rgba(34, 197, 94, 0.1)',
          borderWidth: 2,
          fill: true,
          tension: 0,
          pointRadius: 0,
          pointBackgroundColor: '#22C55E',
          pointBorderColor: '#FFFFFF',
          pointBorderWidth: 2,
          pointHoverRadius: 5,
          pointHoverBackgroundColor: '#22C55E',
          pointHoverBorderColor: '#FFFFFF',
          pointHoverBorderWidth: 2,
        },
      ],
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      interaction: { mode: 'index', intersect: false },
      plugins: {
        legend: {
          display: false,
        },
        tooltip: {
          backgroundColor: '#FFFFFF',
          titleColor: '#0F172A',
          bodyColor: '#0F172A',
          borderColor: '#E2E8F0',
          borderWidth: 1,
          padding: 12,
          displayColors: false,
          callbacks: {
            label: function(context) {
              return 'Rate: ' + formatRate(context.parsed.y);
            },
          },
        },
      },
      scales: {
        x: {
          grid: {
            display: true,
            color: '#E2E8F0',
          },
          ticks: {
            color: '#475569',
            maxTicksLimit: 5,
            maxRotation: 0,
            callback: (_, index) => labels[index]?.split(',')[0],
            font: {
              family: 'Roboto Mono, Consolas, monospace',
              size: 10,
            },
          },
        },
        y: {
          grid: {
            display: true,
            color: '#E2E8F0',
          },
          ticks: {
            color: '#475569',
            font: {
              family: 'Roboto Mono, Consolas, monospace',
              size: 10,
            },
            callback: function(value) {
              return typeof value === 'number' ? formatRate(value) : value;
            },
          },
          min: minRate - padding,
          max: maxRate + padding,
        },
      },
    },
  };
  
  try {
    chartInstance.value = new Chart(chartCanvas.value, config);
  } catch (error) {
    console.error('Error creating chart:', error);
  }
};

// Navigation Functions
const createAlertForPair = (baseCurrency: string, targetCurrency: string) => {
  router.push({
    name: 'alerts',
    query: { base: baseCurrency, target: targetCurrency }
  });
};

// Toast Functions
const showToastMessage = (message: string, type: 'success' | 'error' | 'info') => {
  toastMessage.value = message;
  toastType.value = type;
  showToast.value = true;
};

// Lifecycle
onMounted(() => {
  fetchRates();
});
</script>

<style scoped>
/* Modal Transitions */
.modal-enter-active,
.modal-leave-active {
  transition: opacity 0.3s ease;
}

.modal-enter-from,
.modal-leave-to {
  opacity: 0;
}

.modal-enter-active .bg-blueprint-surface,
.modal-leave-active .bg-blueprint-surface {
  transition: transform 0.3s ease;
}

.modal-enter-from .bg-blueprint-surface,
.modal-leave-to .bg-blueprint-surface {
  transform: scale(0.95);
}

/* Custom Scrollbar */
::-webkit-scrollbar {
  width: 8px;
  height: 8px;
}

::-webkit-scrollbar-track {
  background: #F8FAFC;
}

::-webkit-scrollbar-thumb {
  background: #E2E8F0;
  border-radius: 0;
}

::-webkit-scrollbar-thumb:hover {
  background: #CBD5E1;
}
</style>
