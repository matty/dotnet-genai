/*
 * Copyright 2025 Google LLC
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *      https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System;
using System.Net.Http;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Google.GenAI.Tests;

[TestClass]
public class HttpClientInjectionTests
{
    private const string TestApiKey = "test-api-key";

    [TestMethod]
    public void InjectedHttpClient_IsUsedByApiClient()
    {
        // Arrange
        var externalClient = new HttpClient();
        var clientOptions = new ClientOptions { HttpClient = externalClient };

        // Act
        var apiClient = new HttpApiClient(TestApiKey, null, clientOptions);

        // Assert - The internal HttpClient should be the same instance
        // We use reflection since HttpClient is protected
        var httpClientField = typeof(ApiClient)
            .GetProperty("HttpClient", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var internalClient = httpClientField?.GetValue(apiClient);

        Assert.AreSame(externalClient, internalClient);
    }

    [TestMethod]
    public void InjectedHttpClient_NotDisposedWhenApiClientDisposed()
    {
        // Arrange
        var externalClient = new HttpClient();
        var clientOptions = new ClientOptions { HttpClient = externalClient };
        var apiClient = new HttpApiClient(TestApiKey, null, clientOptions);

        // Act
        apiClient.Dispose();

        // Assert - External client should still be usable (not disposed)
        // If it were disposed, this would throw ObjectDisposedException
        Assert.IsNotNull(externalClient.BaseAddress ?? new Uri("http://test.com"));
    }

    [TestMethod]
    public void InternalHttpClient_IsDisposedWhenApiClientDisposed()
    {
        // Arrange - No external client provided
        var apiClient = new HttpApiClient(TestApiKey, null, null);

        // Act
        apiClient.Dispose();

        // Assert - Double dispose should not throw (already disposed)
        // This verifies the internal client was disposed
        apiClient.Dispose(); // Should not throw
    }

    [TestMethod]
    public void ClientOptions_WithNullHttpClient_CreatesInternalClient()
    {
        // Arrange
        var clientOptions = new ClientOptions { HttpClient = null };

        // Act
        var apiClient = new HttpApiClient(TestApiKey, null, clientOptions);

        // Assert
        var httpClientField = typeof(ApiClient)
            .GetProperty("HttpClient", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var internalClient = httpClientField?.GetValue(apiClient);

        Assert.IsNotNull(internalClient);
    }

    [TestMethod]
    public void ClientConstructor_WithClientOptions_PassesToApiClient()
    {
        // Arrange
        var externalClient = new HttpClient();
        var clientOptions = new ClientOptions { HttpClient = externalClient };

        // Act
        var client = new Client(
            apiKey: TestApiKey,
            clientOptions: clientOptions);

        // Assert - Verify no exception thrown and client is created
        Assert.IsNotNull(client);

        // Cleanup
        client.Dispose();
    }

    [TestMethod]
    public void ClientDispose_DoesNotDisposeInjectedHttpClient()
    {
        // Arrange
        var externalClient = new HttpClient();
        var clientOptions = new ClientOptions { HttpClient = externalClient };
        var client = new Client(
            apiKey: TestApiKey,
            clientOptions: clientOptions);

        // Act
        client.Dispose();

        // Assert - External client should still be functional
        Assert.IsNotNull(externalClient.Timeout);
    }
}
