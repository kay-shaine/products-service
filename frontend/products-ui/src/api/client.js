import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5170',
});

const ordersApi = axios.create({
  baseURL: import.meta.env.VITE_ORDERS_API_BASE_URL || 'http://localhost:5180',
});

const paymentsApi = axios.create({
  baseURL: import.meta.env.VITE_PAYMENTS_API_BASE_URL || 'http://localhost:5190',
});

let authAccessors = {
  getSession: () => ({}),
  onSessionUpdate: () => {},
  onLogout: () => {},
};

export function setAuthToken(token) {
  [api, ordersApi, paymentsApi].forEach((client) => {
    if (token) {
      client.defaults.headers.common.Authorization = `Bearer ${token}`;
    } else {
      delete client.defaults.headers.common.Authorization;
    }
  });
}

export function configureAuthHandlers(accessors) {
  authAccessors = { ...authAccessors, ...accessors };
}

function attachRefreshInterceptor(client) {
  client.interceptors.response.use(
    (response) => response,
    async (error) => {
      const originalRequest = error.config;
      const status = error.response?.status;
      const session = authAccessors.getSession();

      if (status !== 401 || originalRequest?._retry || !session?.refreshToken || originalRequest?.url?.includes('/api/auth/refresh')) {
        return Promise.reject(error);
      }

      originalRequest._retry = true;

      try {
        const nextSession = await refreshSession(session.refreshToken);
        authAccessors.onSessionUpdate(nextSession);
        originalRequest.headers = {
          ...originalRequest.headers,
          Authorization: `Bearer ${nextSession.token}`,
        };
        return client(originalRequest);
      } catch (refreshError) {
        authAccessors.onLogout();
        return Promise.reject(refreshError);
      }
    },
  );
}

attachRefreshInterceptor(api);
attachRefreshInterceptor(ordersApi);
attachRefreshInterceptor(paymentsApi);

export async function login(credentials) {
  const { data } = await api.post('/api/auth/login', credentials);
  return data;
}

export async function refreshSession(refreshToken) {
  const { data } = await api.post('/api/auth/refresh', { refreshToken });
  return data;
}

export async function getCurrentUser() {
  const { data } = await api.get('/api/auth/me');
  return data;
}

export async function forgotPassword(email) {
  const { data } = await api.post('/api/auth/forgot-password', { email });
  return data;
}

export async function resetPassword(payload) {
  await api.post('/api/auth/reset-password', payload);
}

export async function changePassword(payload) {
  await api.post('/api/auth/change-password', payload);
}

export async function getProducts({
  colour,
  search,
  sortBy = 'name',
  sortDirection = 'asc',
  pageNumber = 1,
  pageSize = 5,
} = {}) {
  const { data } = await api.get('/api/products/search', {
    params: {
      colour: colour || undefined,
      search: search || undefined,
      sortBy,
      sortDirection,
      pageNumber,
      pageSize,
    },
  });
  return data;
}

export async function getProductStats() {
  const { data } = await api.get('/api/products/stats');
  return data;
}

export async function createProduct(product) {
  const { data } = await api.post('/api/products', product);
  return data;
}

export async function getOrders() {
  const { data } = await ordersApi.get('/api/orders');
  return data;
}

export async function createOrder(order) {
  const { data } = await ordersApi.post('/api/orders', order);
  return data;
}

export async function updateOrderStatus(id, status) {
  const { data } = await ordersApi.patch(`/api/orders/${id}/status`, { status });
  return data;
}

export async function getPayments() {
  const { data } = await paymentsApi.get('/api/payments');
  return data;
}

export async function createPayment(payment) {
  const { data } = await paymentsApi.post('/api/payments', payment);
  return data;
}

export async function updatePaymentStatus(id, status) {
  const { data } = await paymentsApi.patch(`/api/payments/${id}/status`, { status });
  return data;
}
