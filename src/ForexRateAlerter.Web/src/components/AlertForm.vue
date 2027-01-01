<template>
  <Teleport to="body">
    <Transition name="modal">
      <!-- The overlay scrolls, so the whole form stays reachable on short screens -->
      <div
        v-if="isOpen"
        class="fixed inset-0 z-50 overflow-y-auto bg-blueprint-text bg-opacity-80"
        role="dialog"
        aria-modal="true"
        aria-labelledby="alert-form-title"
      >
        <div class="flex min-h-full items-center justify-center p-3 sm:p-4" @click.self="closeModal">
          <div class="bg-white border-2 border-blueprint-border w-full max-w-2xl">
            <div class="border-b border-blueprint-border pl-4 sm:pl-6 pr-1 sm:pr-3 py-1 flex justify-between items-center">
              <h2 id="alert-form-title" class="font-sans text-lg font-bold text-blueprint-text">
                {{ isEdit ? 'Edit alert' : 'New alert' }}
              </h2>
              <button
                type="button"
                aria-label="Close"
                class="w-11 h-11 flex items-center justify-center text-blueprint-text hover:text-blueprint-error"
                @click="closeModal"
              >
                <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                </svg>
              </button>
            </div>

            <form class="p-4 sm:p-6" @submit.prevent="handleSubmit">
              <div class="grid grid-cols-2 gap-4">
                <div>
                  <label for="alert-base" :class="labelClass">From</label>
                  <select id="alert-base" v-model="formData.baseCurrency" :disabled="isEdit" :class="inputClass" required>
                    <option value="">Select</option>
                    <option v-for="currency in baseOptions" :key="currency" :value="currency">{{ currency }}</option>
                  </select>
                </div>
                <div>
                  <label for="alert-target" :class="labelClass">To</label>
                  <select id="alert-target" v-model="formData.targetCurrency" :disabled="isEdit" :class="inputClass" required>
                    <option value="">Select</option>
                    <option v-for="currency in targetOptions" :key="currency" :value="currency">{{ currency }}</option>
                  </select>
                </div>
                <div>
                  <label for="alert-condition" :class="labelClass">Alert when rate is</label>
                  <select id="alert-condition" v-model.number="formData.condition" :class="inputClass" required>
                    <option :value="1">Above</option>
                    <option :value="2">Below</option>
                    <option :value="3">Equal to</option>
                  </select>
                </div>
                <div>
                  <label for="alert-rate" :class="labelClass">Target rate</label>
                  <input
                    id="alert-rate"
                    v-model="formData.targetRate"
                    type="text"
                    inputmode="decimal"
                    autocomplete="off"
                    pattern="[0-9]*\.?[0-9]{0,6}"
                    title="A number with up to 6 decimals and no commas, for example 1750.5"
                    :placeholder="currentRate ? String(currentRate) : 'e.g. 1750.5'"
                    :class="[inputClass, 'font-mono']"
                    required
                  />
                </div>
              </div>

              <p v-if="currentRate" class="mt-4 text-sm text-blueprint-text">
                Right now: 1 {{ formData.baseCurrency }} =
                <strong class="font-mono">{{ formatRate(currentRate) }}</strong> {{ formData.targetCurrency }}
                <span v-if="comparison && !comparison.met" class="text-blueprint-text-secondary">({{ comparison.text }})</span>
              </p>
              <p v-else-if="formData.baseCurrency && formData.targetCurrency" class="mt-4 text-sm text-blueprint-text-secondary">
                {{ exchangeStore.isLoading ? 'Loading the current rate...' : 'No current rate for this pair.' }}
              </p>
              <p v-if="comparison?.met" class="mt-2 text-sm text-amber-800 bg-amber-50 border border-amber-200 px-3 py-2">
                The rate already meets this target, so the alert would go out at the next hourly check.
              </p>

              <label v-if="isEdit" class="mt-4 flex min-h-[44px] items-center text-sm font-semibold text-blueprint-text">
                <input
                  v-model="formData.isActive"
                  type="checkbox"
                  class="w-5 h-5 mr-3 text-blueprint-primary border-gray-400 focus:ring-blueprint-primary"
                />
                Alert is active
              </label>

              <p v-if="localError || errorMessage" role="alert" class="mt-4 text-sm text-red-700 bg-red-50 border border-red-200 px-3 py-2">
                {{ localError || errorMessage }}
              </p>

              <div class="mt-6 flex gap-3 sm:justify-end">
                <button
                  type="button"
                  class="flex-1 sm:flex-none min-h-[44px] px-6 border border-blueprint-border bg-blueprint-bg text-blueprint-text text-sm font-bold hover:bg-blueprint-text hover:text-white transition-colors"
                  @click="closeModal"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  :disabled="isSubmitting"
                  class="flex-1 sm:flex-none min-h-[44px] px-6 bg-green-700 border border-green-700 text-white text-sm font-bold hover:bg-blueprint-text hover:border-blueprint-text transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  {{ isSubmitting ? 'Saving...' : isEdit ? 'Save changes' : 'Create alert' }}
                </button>
              </div>
            </form>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

<script setup lang="ts">
import { ref, watch, computed } from 'vue';
import { useExchangeStore } from '@/stores/exchange';
import { compareToTarget, conditionNumber, formatRate } from '@/utils/formatters';
import { SUPPORTED_CURRENCIES } from '@/utils/currencies';

export interface AlertFormData {
  baseCurrency: string;
  targetCurrency: string;
  condition: string | number;
  targetRate: string | number | null;
  isActive?: boolean;
}

interface Props {
  isOpen: boolean;
  prefillPair?: string;
  isEdit?: boolean;
  initialData?: AlertFormData | null;
  /** Set by the parent while it saves. The parent closes the form once the save succeeds. */
  isSubmitting?: boolean;
  errorMessage?: string;
}

const props = withDefaults(defineProps<Props>(), {
  prefillPair: '',
  isEdit: false,
  initialData: null,
  isSubmitting: false,
  errorMessage: '',
});

const emit = defineEmits<{
  'close': []
  'submit': [data: AlertFormData]
}>();

const labelClass = 'block text-xs font-bold text-blueprint-text mb-2';
// 16px text on phones stops iOS from zooming the page when a field gets focus
const inputClass =
  'w-full min-h-[44px] px-3 py-2 border border-blueprint-border bg-blueprint-surface text-blueprint-text text-base sm:text-sm focus:outline-none focus:border-blueprint-primary disabled:opacity-60';

const exchangeStore = useExchangeStore();

const emptyForm = (): AlertFormData => ({
  baseCurrency: '',
  targetCurrency: '',
  condition: 1,
  targetRate: null,
  isActive: true,
});

const formData = ref<AlertFormData>(emptyForm());
const localError = ref('');

// An older alert may use a currency that is no longer offered; keep showing it when editing
const options = (selected: string, other: string) =>
  [...new Set([...SUPPORTED_CURRENCIES, ...(selected ? [selected] : [])])].filter(c => c !== other);
const baseOptions = computed(() => options(formData.value.baseCurrency, formData.value.targetCurrency));
const targetOptions = computed(() => options(formData.value.targetCurrency, formData.value.baseCurrency));

const currentRate = computed(
  () => exchangeStore.getRate(formData.value.baseCurrency, formData.value.targetCurrency)?.rate,
);

const comparison = computed(() =>
  compareToTarget(formData.value.condition, Number(formData.value.targetRate), currentRate.value),
);

watch(() => props.isOpen, (isOpen) => {
  if (!isOpen) return;
  localError.value = '';
  exchangeStore.fetchRates();

  if (props.isEdit && props.initialData) {
    formData.value = {
      ...props.initialData,
      condition: conditionNumber(props.initialData.condition),
      targetRate: props.initialData.targetRate?.toString() ?? null,
    };
    return;
  }

  const [baseCurrency = '', targetCurrency = ''] = props.prefillPair.split('/');
  formData.value = { ...emptyForm(), baseCurrency, targetCurrency };
}, { immediate: true });

const closeModal = () => {
  if (!props.isSubmitting) emit('close');
};

const handleSubmit = () => {
  if (props.isSubmitting) return;

  const targetRate = Number(formData.value.targetRate);
  if (!Number.isFinite(targetRate) || targetRate <= 0) {
    localError.value = 'Enter a target rate above zero.';
    return;
  }

  localError.value = '';
  emit('submit', { ...formData.value, condition: Number(formData.value.condition), targetRate });
};
</script>

<style scoped>
.modal-enter-active,
.modal-leave-active {
  transition: opacity 0.2s ease;
}

.modal-enter-from,
.modal-leave-to {
  opacity: 0;
}
</style>
