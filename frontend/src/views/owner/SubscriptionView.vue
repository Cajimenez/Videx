<template>
  <div>
    <h4 class="fw-bold mb-4">{{ $t('subscription.title') }}</h4>

    <div v-if="loading" class="text-center py-5">
      <div class="spinner-border text-primary"></div>
    </div>

    <!-- Active subscription card -->
    <div v-else-if="activeSubscription">
      <div class="videx-card p-4 mb-4" style="max-width:600px;">
        <div class="d-flex justify-content-between align-items-start mb-4">
          <div>
            <span class="badge bg-success rounded-pill mb-2">{{ $t('subscription.active') }}</span>
            <h5 class="fw-bold mb-0">{{ activeSubscription.planName }} {{ $t('subscription.plan') }}</h5>
          </div>
          <div class="text-end">
            <div class="display-6 fw-bold" style="color:var(--videx-primary)">
              ${{ activeSubscription.amount }}<small class="fs-6 text-muted fw-normal">{{ $t('subscription.perMonth') }}</small>
            </div>
          </div>
        </div>

        <div class="row g-3 mb-4">
          <div class="col-6">
            <div class="bg-light rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.started') }}</div>
              <div class="fw-semibold">{{ formatDate(activeSubscription.startDate) }}</div>
            </div>
          </div>
          <div class="col-6">
            <div class="bg-light rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.nextBilling') }}</div>
              <div class="fw-semibold">{{ formatDate(activeSubscription.nextBillingDate) }}</div>
            </div>
          </div>
          <div class="col-6">
            <div class="bg-light rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.paymentMethod') }}</div>
              <div class="fw-semibold">
                <i class="bi bi-credit-card me-1"></i>{{ activeSubscription.paymentMethod }}
              </div>
            </div>
          </div>
          <div class="col-6">
            <div class="bg-light rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.businessName') }}</div>
              <div class="fw-semibold">{{ activeSubscription.businessName }}</div>
            </div>
          </div>
        </div>

        <hr />
        <div class="d-flex justify-content-between align-items-center">
          <small class="text-muted">{{ $t('subscription.autoRenew') }}</small>
          <button class="btn btn-outline-danger btn-sm" @click="cancelSubscription">
            <i class="bi bi-x-circle me-1"></i>{{ $t('subscription.cancel') }}
          </button>
        </div>
      </div>
    </div>

    <!-- No subscription — choose plan -->
    <div v-else>
      <p class="text-muted mb-4">{{ $t('subscription.noSubscription') }}</p>
      <div class="row g-4 justify-content-start">
        <div class="col-md-6 col-lg-5">
          <div class="videx-card p-4 h-100 border-2" style="border-color:var(--videx-primary)!important;">
            <span class="badge rounded-pill mb-3 px-3 py-2" style="background:var(--videx-gradient)">
              {{ $t('subscription.monthlyPlan') }}
            </span>
            <h3 class="fw-bold display-5">$40<small class="fs-5 text-muted fw-normal">{{ $t('subscription.perMonth') }}</small></h3>
            <p class="text-muted small mb-3">{{ $t('subscription.billedMonthly') }}</p>
            <ul class="list-unstyled mb-4">
              <li class="py-1 small" v-for="fKey in featureKeys" :key="fKey">
                <i class="bi bi-check-circle-fill text-success me-2"></i>{{ $t(fKey) }}
              </li>
            </ul>

            <!-- Payment method tabs -->
            <ul class="nav nav-pills mb-3" id="paymentTabs">
              <li class="nav-item">
                <button
                  class="nav-link"
                  :class="{ active: activeTab === 'paypal' }"
                  @click="activeTab = 'paypal'"
                >
                  <i class="bi bi-paypal me-1"></i>PayPal
                </button>
              </li>
              <li class="nav-item">
                <button
                  class="nav-link"
                  :class="{ active: activeTab === 'mercadopago' }"
                  @click="activeTab = 'mercadopago'"
                >
                  <i class="bi bi-credit-card me-1"></i>{{ $t('subscription.cardDetails') }}
                </button>
              </li>
            </ul>

            <!-- PayPal tab -->
            <div v-if="activeTab === 'paypal'">
              <button
                class="btn btn-videx-primary w-100 py-2 fw-bold"
                @click="subscribePayPal"
                :disabled="subscribing || !bizId"
              >
                <span v-if="subscribing" class="spinner-border spinner-border-sm me-2"></span>
                <i v-else class="bi bi-paypal me-2"></i>
                {{ subscribing ? $t('subscription.paypalProcessing') : $t('subscription.payWithPayPal') }}
              </button>
            </div>

            <!-- Kushki / Credit Card tab -->
            <div v-if="activeTab === 'mercadopago'">
              <div class="mb-2">
                <label class="form-label small fw-semibold">{{ $t('subscription.cardName') }}</label>
                <input v-model="card.name" type="text" class="form-control form-control-sm" placeholder="John Doe" />
              </div>
              <div class="mb-2">
                <label class="form-label small fw-semibold">{{ $t('subscription.cardNumber') }}</label>
                <input v-model="card.number" type="text" class="form-control form-control-sm" placeholder="4111 1111 1111 1111" maxlength="19" />
              </div>
              <div class="row g-2 mb-2">
                <div class="col-4">
                  <label class="form-label small fw-semibold">{{ $t('subscription.cardMonth') }}</label>
                  <input v-model="card.expiryMonth" type="text" class="form-control form-control-sm" placeholder="MM" maxlength="2" />
                </div>
                <div class="col-4">
                  <label class="form-label small fw-semibold">{{ $t('subscription.cardYear') }}</label>
                  <input v-model="card.expiryYear" type="text" class="form-control form-control-sm" placeholder="YYYY" maxlength="4" />
                </div>
                <div class="col-4">
                  <label class="form-label small fw-semibold">CVC</label>
                  <input v-model="card.cvc" type="text" class="form-control form-control-sm" placeholder="123" maxlength="4" />
                </div>
              </div>
              <p v-if="cardError" class="text-danger small">{{ cardError }}</p>
              <button
                class="btn btn-videx-primary w-100 py-2 fw-bold"
                @click="subscribeKushki"
                :disabled="subscribing || !bizId"
              >
                <span v-if="subscribing" class="spinner-border spinner-border-sm me-2"></span>
                <i v-else class="bi bi-credit-card me-2"></i>
                {{ subscribing ? $t('subscription.subscribing') : $t('subscription.payWithCard') }}
              </button>
            </div>

            <p v-if="!bizId" class="text-danger small mt-2">
              <RouterLink to="/dashboard/profile">{{ $t('subscription.createProfileFirst') }}</RouterLink>
            </p>
            <p v-if="paymentError" class="text-danger small mt-2">{{ paymentError }}</p>

          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useBusinessStore } from '@/stores/business'
import { useAuthStore } from '@/stores/auth'
import { subscriptionApi } from '@/api/subscriptions'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import dayjs from 'dayjs'

const bizStore = useBusinessStore()
const authStore = useAuthStore()
const { myBusiness } = storeToRefs(bizStore)
const { t } = useI18n()

const activeSubscription = ref(null)
const subscribing = ref(false)
const loading = ref(true)
const bizId = ref(null)
const activeTab = ref('paypal')
const paymentError = ref('')
const cardError = ref('')
const card = ref({ name: '', number: '', expiryMonth: '', expiryYear: '', cvc: '' })
let kushkiInstance = null

const featureKeys = [
  'subscription.features.unlimitedVideos',
  'subscription.features.allLocations',
  'subscription.features.filters',
  'subscription.features.dashboard',
  'subscription.features.clientAccess',
  'subscription.features.support',
]

onMounted(async () => {
  await bizStore.fetchMy()
  if (myBusiness.value) bizId.value = myBusiness.value.id
  await loadSubscription()
  loading.value = false
})

async function loadSubscription() {
  try {
    const { data } = await subscriptionApi.getMy()
    activeSubscription.value = data.find(s => s.status === 0) || null
  } catch {
    activeSubscription.value = null
  }
}

async function subscribePayPal() {
  if (!bizId.value) return
  subscribing.value = true
  paymentError.value = ''
  try {
    const { data } = await subscriptionApi.initiate({
      businessId: bizId.value,
      paymentMethod: 'PayPal',
      paymentToken: null,
      customerEmail: authStore.user?.email ?? null
    })
    // Redirect to PayPal approval URL
    window.location.href = data.approvalUrl
  } catch (e) {
    paymentError.value = e.response?.data?.errors?.[0] || t('subscription.failed')
    subscribing.value = false
  }
}

async function loadKushki() {
  if (kushkiInstance) return kushkiInstance
  const { data: cfg } = await subscriptionApi.getKushkiConfig()
  if (!cfg.publicKey) throw new Error('Kushki not configured')
  await new Promise((resolve, reject) => {
    if (document.querySelector('script[data-kushki]')) return resolve()
    const s = document.createElement('script')
    s.src = 'https://cdn.kushkipagos.com/kushki.min.js'
    s.setAttribute('data-kushki', '1')
    s.onload = resolve
    s.onerror = reject
    document.head.appendChild(s)
  })
  kushkiInstance = new window.Kushki({
    publicMerchantId: cfg.publicKey,
    inTestEnvironment: cfg.inTestEnvironment
  })
  return kushkiInstance
}

async function subscribeKushki() {
  if (!bizId.value) return
  subscribing.value = true
  paymentError.value = ''
  cardError.value = ''
  try {
    const kushki = await loadKushki()

    // Tokenize the card via Kushki.js
    const token = await new Promise((resolve, reject) => {
      kushki.requestSubscriptionToken({
        currency: 'USD',
        card: {
          name: card.value.name,
          number: card.value.number.replace(/\s/g, ''),
          cvc: card.value.cvc,
          expiryMonth: card.value.expiryMonth,
          expiryYear: card.value.expiryYear
        }
      }, (response) => {
        if (response.code) reject(new Error(response.message))
        else resolve(response.token)
      })
    })

    // Send token to backend — subscription is activated immediately
    await subscriptionApi.initiate({
      businessId: bizId.value,
      paymentMethod: 'CreditCard',
      paymentToken: token,
      customerEmail: authStore.user?.email ?? null
    })

    await loadSubscription()
  } catch (e) {
    cardError.value = e.message || t('subscription.paymentFailed')
    paymentError.value = e.response?.data?.errors?.[0] || ''
  } finally {
    subscribing.value = false
  }
}

async function cancelSubscription() {
  if (!confirm(t('subscription.confirmCancel'))) return
  try {
    await subscriptionApi.cancel(activeSubscription.value.id)
    activeSubscription.value = null
  } catch {
    alert(t('subscription.cancelFailed'))
  }
}

function formatDate(date) {
  return date ? dayjs(date).format('MMMM D, YYYY') : '—'
}
</script>
