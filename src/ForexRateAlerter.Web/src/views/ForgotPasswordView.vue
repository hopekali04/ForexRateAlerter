<template>
  <div class="min-h-screen flex items-center justify-center bg-slate-50 py-12 px-4 sm:px-6 lg:px-8">
    <div class="w-full max-w-md bg-white border border-solid border-gray-300 p-6 sm:p-8">
      <div v-if="sent" role="status">
        <h1 class="text-2xl font-bold text-slate-900 mb-2">Check your email</h1>
        <p class="text-gray-600">
          If <span class="font-medium text-slate-900 break-words">{{ email }}</span> has an account, a reset link is on
          its way. It works once and expires in an hour.
        </p>
        <p class="mt-4 text-sm text-gray-600">
          Nothing after a few minutes? Check your spam folder, or
          <button type="button" class="font-medium text-green-600 hover:text-green-500" @click="sent = false">
            try again</button>.
        </p>
      </div>

      <template v-else>
        <h1 class="text-2xl font-bold text-slate-900 mb-2">Reset your password</h1>
        <p class="text-gray-600 mb-8">Enter your account's email address and we'll send you a reset link.</p>

        <form class="space-y-6" @submit.prevent="submit">
          <div>
            <label for="email" class="block text-sm font-medium text-gray-700 mb-2">Email address</label>
            <input
              id="email"
              v-model="email"
              type="email"
              autocomplete="email"
              class="block w-full px-4 py-3 text-slate-900 placeholder-gray-500 bg-white border border-solid border-gray-300 focus:outline-none focus:border-green-500"
              placeholder="Enter your email"
              required
            />
          </div>

          <p v-if="errorMessage" role="alert" class="text-sm text-red-700 bg-red-50 border border-red-200 px-3 py-2">{{ errorMessage }}</p>

          <button
            type="submit"
            :disabled="isLoading"
            class="w-full py-4 px-4 text-base font-semibold text-white bg-green-500 border border-solid border-gray-300 hover:bg-green-600 focus:outline-none focus:bg-green-600 disabled:opacity-50 disabled:cursor-not-allowed"
          >
            {{ isLoading ? 'Sending...' : 'Send reset link' }}
          </button>
        </form>
      </template>

      <p class="mt-8 pt-6 border-t border-solid border-gray-300 text-center text-sm">
        <RouterLink to="/login" class="font-medium text-green-600 hover:text-green-500">Back to sign in</RouterLink>
      </p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import { requestPasswordReset } from '@/services/authService';
import { apiError } from '@/utils/apiError';

const email = ref('');
const sent = ref(false);
const isLoading = ref(false);
const errorMessage = ref('');

const submit = async () => {
  if (isLoading.value) return;

  try {
    isLoading.value = true;
    errorMessage.value = '';
    await requestPasswordReset(email.value);
    sent.value = true;
  } catch (error) {
    errorMessage.value = apiError(error, 'Could not send the reset link. Please try again.');
  } finally {
    isLoading.value = false;
  }
};
</script>
